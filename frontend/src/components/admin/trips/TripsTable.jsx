import {
  Route as RouteIcon,
  Clock,
  ArrowRight,
  ArrowLeft,
  Bus,
  User,
  Calendar,
  CalendarDays,
  Plus,
  Sparkles,
} from 'lucide-react';
import { getTodayDateString, formatTime } from '../../../utils/dateUtils';
import { useLanguage } from '../../../context/useLanguage';
import { useTableSearch } from '../../../hooks/useTableSearch';
import { useGroupedTrips } from '../../../hooks/useGroupedTrips';
import RowActions from '../../common/RowActions';
import TripStatusFilterBar from '../../common/TripStatusFilterBar';

const TRIP_SEARCH_FIELDS = [
  (trip) => trip.routeName,
  (trip) => trip.driverName,
  (trip) => trip.busNumber,
  (trip) => trip.status,
  (trip) => trip.serviceCalendarName,
  (trip) => (trip.direction === 'Outbound' || trip.direction === 'ذهاب' ? 'ذهاب outbound' : 'اياب inbound'),
];

const SECTION_DOT = {
  inprogress: 'bg-sky-500',
  scheduled: 'bg-amber-400',
  completed: 'bg-emerald-500',
  cancelled: 'bg-slate-400',
};

export default function TripsTable({
  trips = [],
  searchTerm = '',
  selectedDate = getTodayDateString(),
  onDateChange,
  onOpenGenerate,
  onAddTrip,
  onEditTrip,
  onDeleteTrip,
}) {
  const { t, isRtl } = useLanguage();
  const isToday = selectedDate === getTodayDateString();
  const ArrowIcon = isRtl ? ArrowLeft : ArrowRight;

  const filteredTrips = useTableSearch(trips, searchTerm, TRIP_SEARCH_FIELDS);
  const { statusFilter, setStatusFilter, counts, visibleSections } = useGroupedTrips(filteredTrips);

  const getSectionTitle = (key) => {
    if (key === 'inprogress') return t.statusInProgress || 'In Progress';
    if (key === 'completed') return t.statusCompleted || 'Completed';
    if (key === 'cancelled') return t.statusCancelled || 'Cancelled';
    return t.statusScheduled || 'Scheduled';
  };

  const renderStatusBadge = (status) => {
    const key = (status || '').toLowerCase();
    const dot =
      key === 'inprogress'
        ? 'bg-sky-500'
        : key === 'completed'
        ? 'bg-emerald-500'
        : key === 'cancelled'
        ? 'bg-slate-400'
        : 'bg-amber-400';

    const label =
      key === 'inprogress'
        ? t.statusInProgress || 'In Progress'
        : key === 'completed'
        ? t.statusCompleted || 'Completed'
        : key === 'cancelled'
        ? t.statusCancelled || 'Cancelled'
        : t.statusScheduled || status || 'Scheduled';

    return (
      <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-medium bg-stone-100 text-slate-700 border border-stone-200">
        <span className={`w-1.5 h-1.5 rounded-full ${dot}`} />
        {label}
      </span>
    );
  };

  return (
    <div className="flex flex-col">
      {/* Date & Actions Toolbar */}
      <div className="px-4 py-3 bg-stone-50 border-b border-stone-200/80 flex flex-wrap items-center justify-between gap-3 text-xs">
        <div className="flex items-center gap-2">
          <Calendar className="w-4 h-4 text-slate-500" />
          <span className="font-semibold text-slate-700">
            {selectedDate ? (
              <>
                {t.trips}:{' '}
                <span className="text-slate-900 font-mono font-bold">
                  {selectedDate} {isToday ? `(${t.today})` : ''}
                </span>
              </>
            ) : (
              <span className="text-slate-900">{t.allDates}</span>
            )}
          </span>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <label className="text-slate-600 flex items-center gap-2 font-medium">
            {t.filterDate}
            <input
              type="date"
              value={selectedDate || ''}
              onChange={(e) => onDateChange?.(e.target.value || null)}
              className="bg-white border border-stone-200 rounded-lg px-2.5 py-1 text-xs text-slate-800 focus:outline-none focus:border-slate-500 font-mono shadow-xs"
            />
          </label>

          {selectedDate !== getTodayDateString() && (
            <button
              type="button"
              onClick={() => onDateChange?.(getTodayDateString())}
              className="px-2.5 py-1 bg-white hover:bg-stone-100 text-slate-700 border border-stone-200 rounded-lg text-xs font-medium transition-colors cursor-pointer"
            >
              {t.today}
            </button>
          )}

          {selectedDate && (
            <button
              type="button"
              onClick={() => onDateChange?.(null)}
              className="px-2.5 py-1 text-slate-600 hover:text-slate-900 hover:bg-stone-200/70 text-xs rounded-lg transition-colors cursor-pointer"
            >
              {t.allDates}
            </button>
          )}

          {onOpenGenerate && (
            <button
              type="button"
              onClick={onOpenGenerate}
              className="inline-flex items-center gap-1.5 px-3 py-1 bg-white hover:bg-stone-100 text-slate-700 border border-stone-300 rounded-lg text-xs font-semibold transition-colors cursor-pointer shadow-2xs"
            >
              <Sparkles className="w-3.5 h-3.5 text-slate-500" />
              <span>{t.generateFromCalendar}</span>
            </button>
          )}

          {onAddTrip && (
            <button
              type="button"
              onClick={onAddTrip}
              className="inline-flex items-center gap-1.5 px-3 py-1 bg-indigo-600 hover:bg-indigo-500 text-white rounded-lg text-xs font-semibold transition-colors cursor-pointer shadow-xs"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>{t.addTrip}</span>
            </button>
          )}
        </div>
      </div>

      {/* Status Filter Bar */}
      {filteredTrips.length > 0 && (
        <TripStatusFilterBar
          statusFilter={statusFilter}
          onChange={setStatusFilter}
          counts={counts}
        />
      )}

      {/* Separated Status Sections */}
      {filteredTrips.length === 0 ? (
        <div className="p-8 text-center text-slate-500 text-sm">
          {t.noData}
        </div>
      ) : (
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
                        <th className="py-2.5 px-4">{t.driver}</th>
                        <th className="py-2.5 px-4">{t.schedule}</th>
                        <th className="py-2.5 px-4">{t.status}</th>
                        <th className="py-2.5 px-4 text-right rtl:text-left">{t.actions}</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-stone-100">
                      {section.items.map((trip) => {
                        const id = trip.tripId || trip.id;
                        const isOutbound =
                          trip.direction === 0 ||
                          trip.direction === '0' ||
                          String(trip.direction || '').toLowerCase() === 'outbound' ||
                          trip.direction === 'ذهاب';
                        const dirDisplay = isOutbound ? t.outbound : t.inbound;

                        return (
                          <tr key={id || trip.routeName} className="hover:bg-stone-50/70 transition-colors">
                            <td className="py-3.5 px-4 font-semibold text-slate-800">
                              <div className="flex items-center gap-2.5">
                                <div className="p-2 bg-stone-50 text-slate-500 rounded-xl border border-stone-200 shrink-0">
                                  <RouteIcon className="w-4 h-4" />
                                </div>
                                <div className="flex flex-col gap-0.5">
                                  <span>{trip.routeName || '-'}</span>
                                  {trip.serviceCalendarName && (
                                    <span className="inline-flex items-center gap-1 text-[10px] font-normal text-slate-500">
                                      <CalendarDays className="w-2.5 h-2.5" />
                                      <span>{trip.serviceCalendarName}</span>
                                    </span>
                                  )}
                                </div>
                              </div>
                            </td>
                            <td className="py-3.5 px-4 text-slate-600 text-[11px]">
                              {dirDisplay}
                            </td>
                            <td className="py-3.5 px-4 text-slate-700">
                              {trip.busNumber ? (
                                <span className="inline-flex items-center gap-1.5 font-mono font-medium">
                                  <Bus className="w-3.5 h-3.5 text-slate-400" /> #{trip.busNumber}
                                </span>
                              ) : (
                                <span className="text-slate-400 italic">-</span>
                              )}
                            </td>
                            <td className="py-3.5 px-4 text-slate-700">
                              {trip.driverName ? (
                                <span className="inline-flex items-center gap-1.5 font-medium">
                                  <User className="w-3.5 h-3.5 text-slate-400" /> {trip.driverName}
                                </span>
                              ) : (
                                <span className="text-slate-400 italic">-</span>
                              )}
                            </td>
                            <td className="py-3.5 px-4 text-slate-700">
                              <div className="flex items-center gap-1.5 font-mono text-[11px] font-medium">
                                <Clock className="w-3.5 h-3.5 text-slate-400" />
                                <span>{formatTime(trip.scheduledStartTime)}</span>
                                <ArrowIcon className="w-3 h-3 text-slate-400" />
                                <span>{formatTime(trip.scheduledArrivalTime)}</span>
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
                            <td className="py-3.5 px-4 text-right rtl:text-left">
                              <RowActions
                                editTitle={t.editTrip}
                                deleteTitle={t.deleteTrip}
                                onEdit={onEditTrip ? () => onEditTrip(trip) : null}
                                onDelete={onDeleteTrip ? () => onDeleteTrip(id) : null}
                              />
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
