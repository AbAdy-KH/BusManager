import { useState } from 'react';
import CalendarsTable from './CalendarsTable';
import CalendarModal from './CalendarModal';
import CalendarTemplatesModal from './CalendarTemplatesModal';
import GenerateTripsModal from '../trips/GenerateTripsModal';
import {
  fetchCalendars,
  deleteCalendar,
  fetchCalendarTemplates,
} from '../../../services/calendarService';
import { fetchTrips } from '../../../services/tripService';
import { useLanguage } from '../../../context/useLanguage';
import { useCrudTab } from '../../../hooks/useCrudTab';

export default function CalendarsTab({
  calendars = [],
  setCalendars,
  calendarTemplates = [],
  setCalendarTemplates,
  routes = [],
  buses = [],
  drivers = [],
  tripDate,
  setTripDate,
  setTrips,
  searchTerm = '',
  isAdmin = false,
  onError,
}) {
  const { t } = useLanguage();
  const [selectedCalendarForSlots, setSelectedCalendarForSlots] = useState(null);
  const [calendarForGenerate, setCalendarForGenerate] = useState(null);

  const {
    isModalOpen,
    setIsModalOpen,
    selectedItemToEdit,
    handleOpenAdd,
    handleOpenEdit,
    handleDelete,
    handleSaved,
  } = useCrudTab({
    fetchItems: fetchCalendars,
    deleteItem: deleteCalendar,
    setItems: setCalendars,
    confirmDeleteMessage: t.confirmDeleteCalendar,
    onError,
  });

  const refreshTemplates = async () => {
    try {
      const updated = await fetchCalendarTemplates();
      setCalendarTemplates?.(updated || []);
    } catch (err) {
      onError?.(err.message);
    }
  };

  const handleGenerated = async (generatedDate) => {
    try {
      setTripDate?.(generatedDate);
      const updatedTrips = await fetchTrips(generatedDate);
      setTrips?.(updatedTrips || []);
    } catch (err) {
      onError?.(err.message);
    }
  };

  return (
    <>
      <CalendarsTable
        calendars={calendars}
        templates={calendarTemplates}
        searchTerm={searchTerm}
        onManageTemplates={setSelectedCalendarForSlots}
        onGenerateTrips={isAdmin ? (cal) => setCalendarForGenerate(cal) : null}
        onAddCalendar={isAdmin ? handleOpenAdd : null}
        onEditCalendar={isAdmin ? handleOpenEdit : null}
        onDeleteCalendar={isAdmin ? handleDelete : null}
      />

      <CalendarModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSuccess={handleSaved}
        calendar={selectedItemToEdit}
      />

      <CalendarTemplatesModal
        isOpen={!!selectedCalendarForSlots}
        onClose={() => setSelectedCalendarForSlots(null)}
        calendar={selectedCalendarForSlots}
        templates={calendarTemplates}
        routes={routes}
        buses={buses}
        drivers={drivers}
        isAdmin={isAdmin}
        onTemplatesChanged={refreshTemplates}
        onOpenGenerate={(cal) => {
          setSelectedCalendarForSlots(null);
          setCalendarForGenerate(cal);
        }}
      />

      <GenerateTripsModal
        isOpen={!!calendarForGenerate}
        onClose={() => setCalendarForGenerate(null)}
        calendars={calendars}
        initialCalendarId={calendarForGenerate?.id || ''}
        defaultDate={tripDate}
        onGenerated={handleGenerated}
      />
    </>
  );
}
