import { AlertCircle, X } from 'lucide-react';
import { useDriverPage } from '../hooks/useDriverPage';
import DriverHeader from '../components/driver/DriverHeader';
import DriverRouteMap from '../components/driver/DriverRouteMap';
import DriverTripsTable from '../components/driver/DriverTripsTable';

export default function DriverPage() {
  const {
    busId,
    coordinates,
    trips,
    loading,
    actionLoadingId,
    actionError,
    clearActionError,
    displayedTrip,
    selectedTripId,
    setSelectedTripId,
    activeRouteStops,
    loadingRouteStops,
    handleStartTrip,
    handleCancelStartTrip,
    handleEndTrip,
    todayDateStr,
  } = useDriverPage();

  return (
    <div className="flex-1 max-w-5xl w-full mx-auto px-4 sm:px-6 py-6 flex flex-col gap-6">
      {/* Header */}
      <DriverHeader />

      {/* Action Error Banner */}
      {actionError && (
        <div className="p-3 bg-rose-50 border border-rose-200 text-rose-800 rounded-xl text-xs flex items-center justify-between gap-2 shadow-xs">
          <div className="flex items-center gap-2">
            <AlertCircle className="w-4 h-4 shrink-0 text-rose-600" />
            <span>{actionError}</span>
          </div>
          <button
            type="button"
            onClick={clearActionError}
            className="text-rose-500 hover:text-rose-800 cursor-pointer p-0.5 rounded"
            aria-label="Dismiss error"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* Live Map for Active / Selected Trip Route & Ordered Stops */}
      <DriverRouteMap
        trip={displayedTrip}
        routeStops={activeRouteStops}
        loadingRouteStops={loadingRouteStops}
        driverCoordinates={coordinates}
        busId={busId}
      />

      {/* Driver Schedule / Assigned Trips for Today */}
      <DriverTripsTable
        trips={trips}
        loading={loading}
        dateStr={todayDateStr}
        busId={busId}
        selectedTripId={selectedTripId}
        onSelectTrip={setSelectedTripId}
        onStartTrip={handleStartTrip}
        onCancelStartTrip={handleCancelStartTrip}
        onEndTrip={handleEndTrip}
        actionLoadingId={actionLoadingId}
      />
    </div>
  );
}
