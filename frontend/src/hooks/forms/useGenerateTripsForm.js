import { useState, useEffect, useMemo } from 'react';
import { useLanguage } from '../../context/useLanguage';
import { generateCalendarTrips } from '../../services/calendarService';
import { getTodayDateString } from '../../utils/dateUtils';

const DAY_KEYS = [
  'sunday',
  'monday',
  'tuesday',
  'wednesday',
  'thursday',
  'friday',
  'saturday',
];

export function useGenerateTripsForm({
  isOpen,
  calendars = [],
  initialCalendarId = '',
  defaultDate = '',
  onGenerated,
}) {
  const { t } = useLanguage();

  const [calendarId, setCalendarId] = useState('');
  const [targetDate, setTargetDate] = useState(getTodayDateString());
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);
  const [result, setResult] = useState(null);

  const activeCalendars = useMemo(
    () => calendars.filter((c) => c.isActive !== false),
    [calendars]
  );

  useEffect(() => {
    if (!isOpen) return;
    setError(null);
    setResult(null);
    setTargetDate(defaultDate || getTodayDateString());

    const fallbackId = activeCalendars[0]?.id || calendars[0]?.id || '';
    setCalendarId(initialCalendarId || fallbackId);
  }, [isOpen, initialCalendarId, defaultDate, activeCalendars, calendars]);

  const selectedCalendar = useMemo(
    () => calendars.find((c) => c.id === calendarId) || null,
    [calendars, calendarId]
  );

  // Client-side preview check if selected calendar operates on targetDate
  const dateWarning = useMemo(() => {
    if (!selectedCalendar || !targetDate) return null;
    const start = String(selectedCalendar.startDate || '').slice(0, 10);
    const end = String(selectedCalendar.endDate || '').slice(0, 10);
    if ((start && targetDate < start) || (end && targetDate > end)) {
      return `Target date (${targetDate}) is outside '${selectedCalendar.name}' range (${start} → ${end}).`;
    }
    const [y, m, d] = targetDate.split('-').map(Number);
    const jsDate = new Date(y, m - 1, d);
    const dayKey = DAY_KEYS[jsDate.getDay()];
    if (!selectedCalendar[dayKey]) {
      return `'${selectedCalendar.name}' is not active on this day of the week.`;
    }
    return null;
  }, [selectedCalendar, targetDate]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!calendarId || !targetDate) {
      setError('Please select a calendar and a target date.');
      return;
    }

    setSubmitting(true);
    setError(null);
    setResult(null);

    try {
      const res = await generateCalendarTrips(calendarId, targetDate);
      setResult(res);
      await onGenerated?.(targetDate, res);
    } catch (err) {
      setError(err.message || 'Failed to generate trips for the selected date.');
    } finally {
      setSubmitting(false);
    }
  };

  return {
    t,
    calendarId,
    setCalendarId,
    targetDate,
    setTargetDate,
    activeCalendars,
    dateWarning,
    submitting,
    error,
    result,
    handleSubmit,
  };
}
