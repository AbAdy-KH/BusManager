import { useState, useEffect, useCallback, useMemo } from 'react';
import { useLanguage } from '../context/useLanguage';
import { useDriverLocationSender } from './useDriverLocationSender';
import {
  fetchMyTrips,
  startTrip,
  cancelStartTrip,
  endTrip,
  fetchTripById,
} from '../services/tripService';
import { fetchStopsByRouteId } from '../services/routeService';
import { getTodayDateString } from '../utils/dateUtils';

export function useDriverPage() {
  const { t } = useLanguage();
  const locationSender = useDriverLocationSender();

  const [trips, setTrips] = useState([]);
  const [loading, setLoading] = useState(true);
  const [actionLoadingId, setActionLoadingId] = useState(null);
  const [actionError, setActionError] = useState(null);

  const [selectedTripId, setSelectedTripId] = useState(null);
  const [activeRouteStops, setActiveRouteStops] = useState([]);
  const [loadingRouteStops, setLoadingRouteStops] = useState(false);

  const clearActionError = useCallback(() => setActionError(null), []);

  const loadDriverTrips = useCallback(async () => {
    try {
      const myTrips = await fetchMyTrips(getTodayDateString());
      setTrips(myTrips || []);
    } catch (err) {
      console.error('Failed to load driver trips:', err);
      setActionError(err.message || 'Failed to load trips.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadDriverTrips();
  }, [loadDriverTrips]);

  const activeInProgressTrip = useMemo(
    () => trips.find((tr) => (tr.status || '').toLowerCase() === 'inprogress') || null,
    [trips]
  );

  const displayedTrip = useMemo(() => {
    if (selectedTripId) {
      const found = trips.find((tr) => (tr.tripId || tr.id) === selectedTripId);
      if (found) return found;
    }
    return activeInProgressTrip || trips[0] || null;
  }, [trips, selectedTripId, activeInProgressTrip]);

  useEffect(() => {
    if (!displayedTrip) {
      setActiveRouteStops([]);
      return;
    }

    let cancelled = false;

    async function resolveAndLoadStops() {
      setLoadingRouteStops(true);
      try {
        let routeId = displayedTrip.routeId;

        if (!routeId) {
          const tripId = displayedTrip.tripId || displayedTrip.id;
          if (tripId) {
            const fullTrip = await fetchTripById(tripId);
            routeId = fullTrip?.routeId;
          }
        }

        if (!routeId) {
          if (!cancelled) setActiveRouteStops([]);
          return;
        }

        const stops = await fetchStopsByRouteId(routeId);
        if (!cancelled) {
          setActiveRouteStops(stops || []);
        }
      } catch {
        if (!cancelled) setActiveRouteStops([]);
      } finally {
        if (!cancelled) setLoadingRouteStops(false);
      }
    }

    resolveAndLoadStops();

    return () => {
      cancelled = true;
    };
  }, [displayedTrip]);

  const runTripAction = async (tripId, actionFn, onSuccess) => {
    if (!tripId) return;
    setActionLoadingId(tripId);
    setActionError(null);
    try {
      await actionFn(tripId);
      onSuccess?.(tripId);
      await loadDriverTrips();
    } catch (err) {
      setActionError(err.message || 'Trip action failed.');
    } finally {
      setActionLoadingId(null);
    }
  };

  const handleStartTrip = (tripId) =>
    runTripAction(tripId, startTrip, (id) => setSelectedTripId(id));

  const handleCancelStartTrip = (tripId) => {
    if (!tripId || !window.confirm(t.confirmCancelStartTrip)) return;
    return runTripAction(tripId, cancelStartTrip);
  };

  const handleEndTrip = (tripId) => runTripAction(tripId, endTrip);

  return {
    ...locationSender,
    trips,
    loading,
    actionLoadingId,
    actionError,
    clearActionError,
    displayedTrip,
    selectedTripId: displayedTrip?.tripId || displayedTrip?.id || null,
    setSelectedTripId,
    activeRouteStops,
    loadingRouteStops,
    loadDriverTrips,
    handleStartTrip,
    handleCancelStartTrip,
    handleEndTrip,
    todayDateStr: getTodayDateString(),
  };
}
