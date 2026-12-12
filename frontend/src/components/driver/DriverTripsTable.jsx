import {
  Route as RouteIcon,
  Calendar,
  Clock,
  Play,
  Square,
  RotateCcw,
  CheckCircle2,
  Map as MapIcon,
} from 'lucide-react';
import { useLanguage } from '../../context/useLanguage';
import { useGroupedTrips } from '../../hooks/useGroupedTrips';
import { formatTime } from '../../utils/dateUtils';
import TripStatusFilterBar from '../common/TripStatusFilterBar';

const SECTION_DOT = {
  inprogress: 'bg-sky-500',
  scheduled: 'bg-amber-400',
  completed: 'bg-emerald-500',
  cancelled: 'bg-slate-400',
};

export default function DriverTripsTable({
  trips = [],
  loading,
  dateStr,
  busId,
  selectedTripId,
  onSelectTrip,
  onStartTrip,
  onCancelStartTrip,
  onEndTrip,
  actionLoadingId,
}) {
  const { t } = useLanguage();
  const { statusFilter, setStatusFilter, counts, visibleSections } = useGroupedTrips(trips);

  const getSectionTitle = (key) => {
    if (key === 'inprogress') return t.statusInProgress || 'In Progress';
    if (key === 'completed') return t.statusCompleted || 'Completed';
    if (key === 'cancelled') return t.statusCancelled || 'Cancelled';
    return t.statusScheduled || 'Scheduled';
  };

  const renderStatusBadge = (status) => {
    const s = (status || '').toLowerCase();
    const dot =
      s === 'inprogress'
        ? 'bg-sky-500'
        : s === 'completed'
        ? 'bg-emerald-500'
        : s === 'cancelled'
        ? 'bg-slate-400'
        : 'bg-amber-400';

    const label =
      s === 'inprogress'
        ? t.statusInProgress || 'In Progress'
        : s === 'completed'
        ? t.statusCompleted || 'Completed'
        : s === 'cancelled'
        ? t.statusCancelled || 'Cancelled'
        : t.statusScheduled || 'Scheduled';

    return (
      <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-medium bg-stone-100 text-slate-700 border border-stone-200">
        <span className={`w-1.5 h-1.5 rounded-full ${dot}`} />
        {label}
      </span>
    );
  };

  const formatDirection = (direction) => {
    if (direction === null || direction === undefined || direction === '') return '-';
    const d = direction.toString().toLowerCase();
    if (d === 'outbound' || d === '0') return t.outbound || 'Outbound';
    if (d === 'inbound' || d === '1') return t.inbound || 'Inbound';
    return direction;
  };

  return (
    <div className="bg-white border border-stone-200/90 rounded-2xl shadow-sm overflow-hidden flex flex-col">
      {/* Header */}
      <div className="p-4 border-b border-stone-200/80 bg-stone-50/50 flex items-center justify-between">
        <div className="flex items-center gap-2">
          <div className="p-1.5 rounded-lg bg-stone-100 text-slate-600">
            <RouteIcon className="w-4 h-4" />
          </div>
          <h2 className="text-xs font-bold text-slate-800 tracking-wide uppercase">
            {t.trips} ({t.today})
          </h2>
        </div>
        <div className="flex items-center gap-1.5 text-slate-500 text-xs font-mono">
          <Calendar className="w-3.5 h-3.5 text-slate-400" />
          <span>{dateStr}</span>
        </div>
      </div>

      {/* Status Filter Bar */}
      {!loading && trips.length > 0 && (
        <TripStatusFilterBar
          statusFilter={statusFilter}
          onChange={setStatusFilter}
          counts={counts}
        />
      )}

      {/* Empty State */}
      {!loading && trips.length === 0 && (
        <div className="p-8 text-center text-slate-500 text-xs">
          {t.noData || 'No trips assigned for today.'}
        </div>
      )}

      {/* Separated Status Sections */}
      {!loading && trips.length > 0 && (
        <div className="divide-y divide-stone-200">
          {visibleSections.map((section) => (
            <div key={section.key} className="flex flex-col">
              <div className="px-4 py-2 bg-stone-50/90 border-b border-stone-200/70 flex items-center justify-between text-xs font-semibold text-slate-700">
                <div className="flex items-center gap-2">
                  <span className={`w-2 h-2 rounded-full ${SECTION_DOT[section.key] || 'bg-slate-400'}`} />
                  <span>{getSectionTitle(section.key)}</span>
                </div>
                <span className="px-2 py-0.5 rounded-md text-[10px] font-mono bg-white text-slate-500 border border-stone-200">
                  {section.items.length}
                </span>
              </div>

              {section.items.length === 0 ? (
                <div className="p-6 text-center text-slate-400 text-xs">
                  {t.noTripsInCategory}
                </div>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-left rtl:text-right text-xs">
                    <thead className="bg-white text-slate-400 uppercase font-semibold tracking-wider border-b border-stone-100">
                      <tr>
                        <th className="py-2.5 px-4">{t.route}</th>
                        <th className="py-2.5 px-4">{t.direction}</th>
                        <th className="py-2.5 px-4">{t.bus || t.buses}</th>
                        <th className="py-2.5 px-4">{t.schedule}</th>
                        <th className="py-2.5 px-4">{t.status}</th>
                        <th className="py-2.5 px-4 text-center">{t.actions}</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-stone-100">
                      {section.items.map((trip) => {
                        const tripId = trip.tripId || trip.id;
                        const statusNormalized = (trip.status || '').toLowerCase();
                        const isScheduled = statusNormalized === 'scheduled' || !trip.status;
                        const isInProgress = statusNormalized === 'inprogress';
                        const isCompleted = statusNormalized === 'completed';
                        const isCurrentActionLoading = actionLoadingId === tripId;
                        const isSelectedOnMap = selectedTripId === tripId;

                        return (
                          <tr
                            key={tripId || trip.routeName}
                            onClick={() => onSelectTrip?.(tripId)}
                            className={`transition-colors cursor-pointer ${
                              isSelectedOnMap
                                ? 'bg-stone-100/80'
                                : 'hover:bg-stone-50/70'
                            }`}
                          >
                            <td className="py-3.5 px-4 font-semibold text-slate-800">
                              <div className="flex items-center gap-2.5">
                                <div
                                  className={`p-2 rounded-xl border ${
                                    isSelectedOnMap
                                      ? 'bg-slate-800 text-white border-slate-800'
                                      : 'bg-stone-50 text-slate-500 border-stone-200'
                                  }`}
                                >
                                  <RouteIcon className="w-4 h-4" />
                                </div>
                                <span>{trip.routeName || '-'}</span>
                              </div>
                            </td>

                            <td className="py-3.5 px-4 text-slate-600 text-[11px]">
                              {formatDirection(trip.direction)}
                            </td>

                            <td className="py-3.5 px-4 text-slate-700 font-mono font-medium">
                              #{trip.busNumber || busId || '-'}
                            </td>

                            <td className="py-3.5 px-4 text-slate-700 font-mono text-[11px]">
                              <div className="flex items-center gap-1.5 font-medium">
                                <Clock className="w-3.5 h-3.5 text-slate-400" />
                                <span>
                                  {formatTime(trip.scheduledStartTime)} - {formatTime(trip.scheduledArrivalTime)}
                                </span>
                              </div>
                              {(trip.actualStartTime || trip.actualArrivalTime) && (
                                <div className="mt-1 text-[10px] text-slate-500 font-sans">
                                  {trip.actualStartTime && (
                                    <span>
                                      {t.actualStartTime || 'Actual Start'}: {formatTime(trip.actualStartTime)}{' '}
                                    </span>
                                  )}
                                  {trip.actualArrivalTime && (
                                    <span>
                                      | {t.actualArrivalTime || 'Actual Arrival'}: {formatTime(trip.actualArrivalTime)}
                                    </span>
                                  )}
                                </div>
                              )}
                            </td>

                            <td className="py-3.5 px-4">
                              {renderStatusBadge(trip.status)}
                            </td>

                            <td
                              className="py-3.5 px-4 text-center"
                              onClick={(e) => e.stopPropagation()}
                            >
                              <div className="inline-flex flex-wrap items-center gap-1.5 justify-center">
                                <button
                                  type="button"
                                  onClick={() => onSelectTrip?.(tripId)}
                                  title={t.previewRoute}
                                  className={`inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium border transition-colors cursor-pointer ${
                                    isSelectedOnMap
                                      ? 'bg-slate-800 text-white border-slate-800'
                                      : 'bg-white text-slate-600 border-stone-200 hover:bg-stone-50'
                                  }`}
                                >
                                  <MapIcon className="w-3.5 h-3.5" />
                                  <span className="hidden sm:inline">{t.previewRoute}</span>
                                </button>

                                {isScheduled && (
                                  <button
                                    type="button"
                                    disabled={isCurrentActionLoading}
                                    onClick={() => onStartTrip?.(tripId)}
                                    className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg font-semibold text-xs bg-emerald-600 hover:bg-emerald-500 text-white cursor-pointer transition-colors disabled:opacity-60"
                                    title={t.startTrip}
                                  >
                                    {isCurrentActionLoading ? (
                                      <div className="w-3.5 h-3.5 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                                    ) : (
                                      <Play className="w-3.5 h-3.5 fill-current" />
                                    )}
                                    <span>{isCurrentActionLoading ? (t.startingTrip || 'Starting...') : (t.startTrip || 'Start Trip')}</span>
                                  </button>
                                )}

                                {isInProgress && (
                                  <>
                                    <button
                                      type="button"
                                      disabled={isCurrentActionLoading}
                                      onClick={() => onCancelStartTrip?.(tripId)}
                                      className="inline-flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg font-medium text-xs bg-white hover:bg-stone-100 text-slate-700 border border-stone-300 cursor-pointer transition-colors disabled:opacity-60"
                                      title={t.cancelStartTrip}
                                    >
                                      <RotateCcw className="w-3.5 h-3.5" />
                                      <span>{t.cancelStartTrip || 'Cancel Start'}</span>
                                    </button>

                                    <button
                                      type="button"
                                      disabled={isCurrentActionLoading}
                                      onClick={() => onEndTrip?.(tripId)}
                                      className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg font-semibold text-xs bg-rose-600 hover:bg-rose-500 text-white cursor-pointer transition-colors disabled:opacity-60"
                                      title={t.endTrip}
                                    >
                                      {isCurrentActionLoading ? (
                                        <div className="w-3.5 h-3.5 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                                      ) : (
                                        <Square className="w-3.5 h-3.5 fill-current" />
                                      )}
                                      <span>{isCurrentActionLoading ? (t.endingTrip || 'Ending...') : (t.endTrip || 'End Trip')}</span>
                                    </button>
                                  </>
                                )}

                                {isCompleted && (
                                  <span className="inline-flex items-center gap-1 px-2.5 py-1.5 text-xs font-medium text-slate-500">
                                    <CheckCircle2 className="w-3.5 h-3.5 text-emerald-600" />
                                    <span>{t.statusCompleted || 'Completed'}</span>
                                  </span>
                                )}
                              </div>
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
