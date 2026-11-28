import { useState, useEffect, useMemo } from 'react';
import { useLanguage } from '../../context/useLanguage';
import {
  createCalendarTemplate,
  updateCalendarTemplate,
  deleteCalendarTemplate,
} from '../../services/calendarService';

function toTimeInput(timeSpanStr, fallback = '08:00') {
  if (!timeSpanStr) return fallback;
  return String(timeSpanStr).slice(0, 5);
}

function toTimeSpanPayload(timeInputStr) {
  if (!timeInputStr) return '08:00:00';
  return timeInputStr.length === 5 ? `${timeInputStr}:00` : timeInputStr;
}

export function useCalendarTemplatesModal({
  isOpen,
  calendar,
  templates = [],
  routes = [],
  buses = [],
  drivers = [],
  onTemplatesChanged,
}) {
  const { t, isRtl } = useLanguage();

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingSlot, setEditingSlot] = useState(null);

  const [routeId, setRouteId] = useState('');
  const [busId, setBusId] = useState('');
  const [driverId, setDriverId] = useState('');
  const [departureTime, setDepartureTime] = useState('08:00');
  const [arrivalTime, setArrivalTime] = useState('09:00');
  const [direction, setDirection] = useState(0);
  const [notes, setNotes] = useState('');
  const [isActive, setIsActive] = useState(true);

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);

  const calendarTemplates = useMemo(() => {
    if (!calendar?.id) return [];
    return templates
      .filter((tpl) => tpl.serviceCalendarId === calendar.id)
      .sort((a, b) => String(a.departureTime).localeCompare(String(b.departureTime)));
  }, [calendar?.id, templates]);

  useEffect(() => {
    if (!isOpen) {
      setIsFormOpen(false);
      setEditingSlot(null);
      setError(null);
    }
  }, [isOpen, calendar?.id]);

  const openAddSlot = () => {
    setEditingSlot(null);
    setError(null);
    setRouteId(routes[0]?.id || '');
    const activeBuses = buses.filter((b) => b.isActive !== false);
    setBusId(activeBuses[0]?.id || buses[0]?.id || '');
    const firstDriver = drivers[0];
    setDriverId(firstDriver?.driverId || firstDriver?.id || '');
    setDepartureTime('08:00');
    setArrivalTime('09:00');
    setDirection(0);
    setNotes('');
    setIsActive(true);
    setIsFormOpen(true);
  };

  const openEditSlot = (slot) => {
    setEditingSlot(slot);
    setError(null);
    setRouteId(slot.routeId || '');
    setBusId(slot.busId || '');
    setDriverId(slot.driverId || '');
    setDepartureTime(toTimeInput(slot.departureTime, '08:00'));
    setArrivalTime(toTimeInput(slot.arrivalTime, '09:00'));
    const isInbound =
      slot.direction === 1 ||
      String(slot.direction || '').toLowerCase() === 'inbound';
    setDirection(isInbound ? 1 : 0);
    setNotes(slot.notes || '');
    setIsActive(slot.isActive !== false);
    setIsFormOpen(true);
  };

  const closeSlotForm = () => {
    setIsFormOpen(false);
    setEditingSlot(null);
    setError(null);
  };

  const handleSaveSlot = async (e) => {
    e.preventDefault();
    if (!calendar?.id) return;

    if (!busId || !driverId) {
      setError('Please select both a bus and a driver for this slot.');
      return;
    }

    if (!departureTime || !arrivalTime) {
      setError('Please specify departure and arrival times.');
      return;
    }

    setSubmitting(true);
    setError(null);

    const payload = {
      serviceCalendarId: calendar.id,
      routeId: routeId || null,
      busId,
      driverId,
      departureTime: toTimeSpanPayload(departureTime),
      arrivalTime: toTimeSpanPayload(arrivalTime),
      direction: Number(direction),
      notes: notes.trim() || null,
      isActive: Boolean(isActive),
    };

    try {
      if (editingSlot) {
        await updateCalendarTemplate(editingSlot.id, payload);
      } else {
        await createCalendarTemplate(payload);
      }
      await onTemplatesChanged?.();
      closeSlotForm();
    } catch (err) {
      setError(err.message || 'Failed to save recurring trip slot.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleDeleteSlot = async (slotId) => {
    if (!slotId) return;
    if (window.confirm(t.confirmDeleteSlot)) {
      try {
        await deleteCalendarTemplate(slotId);
        await onTemplatesChanged?.();
      } catch (err) {
        setError(err.message || 'Failed to delete slot.');
      }
    }
  };

  return {
    t,
    isRtl,
    calendarTemplates,
    isFormOpen,
    editingSlot,
    routeId,
    setRouteId,
    busId,
    setBusId,
    driverId,
    setDriverId,
    departureTime,
    setDepartureTime,
    arrivalTime,
    setArrivalTime,
    direction,
    setDirection,
    notes,
    setNotes,
    isActive,
    setIsActive,
    submitting,
    error,
    openAddSlot,
    openEditSlot,
    closeSlotForm,
    handleSaveSlot,
    handleDeleteSlot,
  };
}
