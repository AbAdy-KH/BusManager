import { useState, useEffect } from 'react';
import { useLanguage } from '../../context/useLanguage';
import { createCalendar, updateCalendar, fetchCalendarById } from '../../services/calendarService';
import { getTodayDateString } from '../../utils/dateUtils';

const DEFAULT_DAYS = {
  sunday: true,
  monday: true,
  tuesday: true,
  wednesday: true,
  thursday: true,
  friday: false,
  saturday: false,
};

function toDateInput(isoStr, fallback = '') {
  if (!isoStr) return fallback;
  return String(isoStr).slice(0, 10);
}

function getDefaultEndDate() {
  const d = new Date();
  d.setMonth(d.getMonth() + 4);
  const year = d.getFullYear();
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function useCalendarForm({ isOpen, calendar, onSuccess, onClose }) {
  const { t } = useLanguage();
  const isEdit = !!calendar;

  const [name, setName] = useState('');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [days, setDays] = useState(DEFAULT_DAYS);
  const [isActive, setIsActive] = useState(true);

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!isOpen) return;
    setError(null);

    const populate = (c) => {
      setName(c.name || '');
      setStartDate(toDateInput(c.startDate, getTodayDateString()));
      setEndDate(toDateInput(c.endDate, getDefaultEndDate()));
      setDays({
        sunday: Boolean(c.sunday),
        monday: Boolean(c.monday),
        tuesday: Boolean(c.tuesday),
        wednesday: Boolean(c.wednesday),
        thursday: Boolean(c.thursday),
        friday: Boolean(c.friday),
        saturday: Boolean(c.saturday),
      });
      setIsActive(c.isActive !== false);
    };

    if (isEdit) {
      if (calendar.name !== undefined && calendar.startDate !== undefined) {
        populate(calendar);
      } else if (calendar.id) {
        fetchCalendarById(calendar.id)
          .then((full) => {
            if (full) populate(full);
          })
          .catch(() => {
            setError('Failed to load calendar details.');
          });
      }
    } else {
      setName('');
      setStartDate(getTodayDateString());
      setEndDate(getDefaultEndDate());
      setDays(DEFAULT_DAYS);
      setIsActive(true);
    }
  }, [isOpen, calendar, isEdit]);

  const toggleDay = (dayKey) => {
    setDays((prev) => ({ ...prev, [dayKey]: !prev[dayKey] }));
  };

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (!name.trim()) {
      setError('Calendar name is required.');
      return;
    }

    if (!startDate || !endDate || endDate < startDate) {
      setError('End date must be on or after start date.');
      return;
    }

    const hasAnyDay = Object.values(days).some(Boolean);
    if (!hasAnyDay) {
      setError('Please select at least one operating day of the week.');
      return;
    }

    setSubmitting(true);
    setError(null);

    const payload = {
      name: name.trim(),
      startDate,
      endDate,
      ...days,
      isActive: Boolean(isActive),
    };

    try {
      if (isEdit) {
        await updateCalendar(calendar.id, payload);
      } else {
        await createCalendar(payload);
      }
      onSuccess?.();
      onClose?.();
    } catch (err) {
      setError(err.message || 'Failed to save service calendar.');
    } finally {
      setSubmitting(false);
    }
  };

  return {
    t,
    isEdit,
    name,
    setName,
    startDate,
    setStartDate,
    endDate,
    setEndDate,
    days,
    toggleDay,
    isActive,
    setIsActive,
    submitting,
    error,
    handleSubmit,
  };
}
