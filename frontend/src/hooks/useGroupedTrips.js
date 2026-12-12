import { useState, useMemo } from 'react';

function normalizeStatus(status) {
  const s = (status || '').toLowerCase();
  if (s === 'inprogress' || s === '1') return 'inprogress';
  if (s === 'completed' || s === '2') return 'completed';
  if (s === 'cancelled' || s === '3') return 'cancelled';
  return 'scheduled';
}

/**
 * Separates trips cleanly into In Progress, Scheduled, Completed, and Cancelled buckets,
 * and manages an optional status filter ('all' | 'inprogress' | 'scheduled' | 'completed').
 */
export function useGroupedTrips(trips = []) {
  const [statusFilter, setStatusFilter] = useState('all');

  const grouped = useMemo(() => {
    const buckets = {
      inprogress: [],
      scheduled: [],
      completed: [],
      cancelled: [],
    };

    trips.forEach((trip) => {
      const key = normalizeStatus(trip.status);
      buckets[key].push(trip);
    });

    return buckets;
  }, [trips]);

  const counts = useMemo(
    () => ({
      all: trips.length,
      inprogress: grouped.inprogress.length,
      scheduled: grouped.scheduled.length,
      completed: grouped.completed.length,
      cancelled: grouped.cancelled.length,
    }),
    [trips.length, grouped]
  );

  const visibleSections = useMemo(() => {
    const orderedKeys = ['inprogress', 'scheduled', 'completed', 'cancelled'];
    if (statusFilter !== 'all') {
      return [{ key: statusFilter, items: grouped[statusFilter] || [] }];
    }
    return orderedKeys
      .map((key) => ({ key, items: grouped[key] }))
      .filter((section) => section.items.length > 0);
  }, [statusFilter, grouped]);

  return {
    statusFilter,
    setStatusFilter,
    grouped,
    counts,
    visibleSections,
  };
}
