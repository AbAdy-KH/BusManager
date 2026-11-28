import {
  X,
  CalendarDays,
  Plus,
  Clock,
  Bus,
  User,
  Route as RouteIcon,
  ArrowRight,
  ArrowLeft,
  AlertCircle,
  Sparkles,
} from 'lucide-react';
import { useCalendarTemplatesModal } from '../../../hooks/forms/useCalendarTemplatesModal';
import RowActions from '../../common/RowActions';
import StatusBadge from '../../common/StatusBadge';

export default function CalendarTemplatesModal({
  isOpen,
  onClose,
  calendar = null,
  templates = [],
  routes = [],
  buses = [],
  drivers = [],
  isAdmin = false,
  onTemplatesChanged,
  onOpenGenerate,
}) {
  const {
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
  } = useCalendarTemplatesModal({
    isOpen,
    calendar,
    templates,
    routes,
    buses,
    drivers,
    onTemplatesChanged,
  });

  if (!isOpen || !calendar) return null;

  const ArrowIcon = isRtl ? ArrowLeft : ArrowRight;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs animate-fadeIn">
      <div className="bg-white rounded-2xl shadow-2xl border border-stone-200 max-w-4xl w-full overflow-hidden flex flex-col max-h-[90vh]">
        {/* Header */}
        <div className="bg-stone-50 px-6 py-4 border-b border-stone-200 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <div className="p-2 bg-indigo-50 text-indigo-600 rounded-xl border border-indigo-100">
              <CalendarDays className="w-4 h-4" />
            </div>
            <div>
              <h2 className="text-sm font-bold text-slate-800">{calendar.name}</h2>
              <p className="text-[11px] text-slate-500 font-mono">
                {String(calendar.startDate).slice(0, 10)} → {String(calendar.endDate).slice(0, 10)} •{' '}
                {calendarTemplates.length} {t.tripSlots}
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2">
            {isAdmin && !isFormOpen && (
              <button
                type="button"
                onClick={openAddSlot}
                className="inline-flex items-center gap-1.5 px-3 py-1.5 bg-indigo-600 hover:bg-indigo-500 text-white rounded-xl text-xs font-semibold transition-colors cursor-pointer shadow-xs"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>{t.addTripSlot}</span>
              </button>
            )}

            <button
              type="button"
              onClick={onClose}
              className="text-slate-400 hover:text-slate-700 p-1.5 rounded-lg hover:bg-stone-200/60 transition-colors cursor-pointer"
            >
              <X className="w-4 h-4" />
            </button>
          </div>
        </div>

        <div className="flex-1 overflow-y-auto">
          {error && (
            <div className="m-4 p-3 bg-rose-50 border border-rose-200 rounded-xl text-rose-700 text-xs flex items-start gap-2">
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
              <span>{error}</span>
            </div>
          )}

          {/* Collapsible Add / Edit Recurring Slot Form */}
          {isFormOpen && (
            <form
              onSubmit={handleSaveSlot}
              className="m-4 p-4 bg-indigo-50/40 border border-indigo-200/80 rounded-2xl space-y-3"
            >
              <div className="flex items-center justify-between">
                <h3 className="text-xs font-bold text-indigo-900">
                  {editingSlot ? t.editTripSlot : t.addTripSlot}
                </h3>
                <button
                  type="button"
                  onClick={closeSlotForm}
                  className="text-xs text-slate-500 hover:text-slate-800 cursor-pointer"
                >
                  {t.cancel}
                </button>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.route}
                  </label>
                  <select
                    value={routeId}
                    onChange={(e) => setRouteId(e.target.value)}
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500"
                  >
                    <option value="">-- {t.selectRouteOptional} --</option>
                    {routes.map((r) => (
                      <option key={r.id} value={r.id}>
                        {r.name} ({r.code})
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.selectBus} <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={busId}
                    onChange={(e) => setBusId(e.target.value)}
                    required
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500"
                  >
                    <option value="">-- {t.selectBus} --</option>
                    {buses.map((b) => (
                      <option key={b.id} value={b.id}>
                        {t.busNumber} #{b.number} ({b.plateNumber})
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.selectDriver} <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={driverId}
                    onChange={(e) => setDriverId(e.target.value)}
                    required
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500"
                  >
                    <option value="">-- {t.selectDriver} --</option>
                    {drivers.map((d) => {
                      const id = d.driverId || d.id;
                      return (
                        <option key={id} value={id}>
                          {d.name}
                        </option>
                      );
                    })}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.departureTime} <span className="text-rose-500">*</span>
                  </label>
                  <input
                    type="time"
                    value={departureTime}
                    onChange={(e) => setDepartureTime(e.target.value)}
                    required
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 font-mono focus:outline-none focus:border-indigo-500"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.arrivalTime} <span className="text-rose-500">*</span>
                  </label>
                  <input
                    type="time"
                    value={arrivalTime}
                    onChange={(e) => setArrivalTime(e.target.value)}
                    required
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 font-mono focus:outline-none focus:border-indigo-500"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.direction}
                  </label>
                  <select
                    value={direction}
                    onChange={(e) => setDirection(Number(e.target.value))}
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500"
                  >
                    <option value={0}>{t.outbound}</option>
                    <option value={1}>{t.inbound}</option>
                  </select>
                </div>

                <div>
                  <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                    {t.status}
                  </label>
                  <select
                    value={isActive ? 'true' : 'false'}
                    onChange={(e) => setIsActive(e.target.value === 'true')}
                    className="w-full px-2.5 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500"
                  >
                    <option value="true">{t.active}</option>
                    <option value="false">{t.inactive}</option>
                  </select>
                </div>
              </div>

              <div className="flex items-center justify-between gap-3 pt-1">
                <input
                  type="text"
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  placeholder={t.tripNotesPlaceholder}
                  className="flex-1 px-3 py-1.5 bg-white border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500"
                />

                <div className="flex items-center gap-2">
                  <button
                    type="button"
                    onClick={closeSlotForm}
                    className="px-3 py-1.5 text-xs font-medium text-slate-600 bg-white border border-stone-200 rounded-xl hover:bg-stone-50 cursor-pointer"
                  >
                    {t.cancel}
                  </button>
                  <button
                    type="submit"
                    disabled={submitting}
                    className="px-4 py-1.5 text-xs font-semibold text-white bg-indigo-600 hover:bg-indigo-500 rounded-xl shadow-xs cursor-pointer disabled:opacity-50"
                  >
                    {t.save}
                  </button>
                </div>
              </div>
            </form>
          )}

          {/* Slots Table */}
          {calendarTemplates.length === 0 ? (
            <div className="p-10 text-center text-slate-500 text-xs">
              {t.noTripSlotsYet}
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left rtl:text-right text-xs">
                <thead className="bg-stone-50 text-slate-500 uppercase font-bold tracking-wider border-b border-stone-200/80">
                  <tr>
                    <th className="py-3 px-4">{t.schedule}</th>
                    <th className="py-3 px-4">{t.route}</th>
                    <th className="py-3 px-4">{t.direction}</th>
                    <th className="py-3 px-4">{t.buses}</th>
                    <th className="py-3 px-4">{t.driver}</th>
                    <th className="py-3 px-4">{t.status}</th>
                    {isAdmin && (
                      <th className="py-3 px-4 text-right rtl:text-left">{t.actions}</th>
                    )}
                  </tr>
                </thead>
                <tbody className="divide-y divide-stone-100">
                  {calendarTemplates.map((slot) => {
                    const isOutbound =
                      slot.direction === 0 ||
                      String(slot.direction || '').toLowerCase() === 'outbound';
                    return (
                      <tr key={slot.id} className="hover:bg-amber-50/30 transition-colors">
                        <td className="py-3 px-4 font-mono font-semibold text-slate-800">
                          <div className="inline-flex items-center gap-1.5">
                            <Clock className="w-3.5 h-3.5 text-indigo-600" />
                            <span>{String(slot.departureTime).slice(0, 5)}</span>
                            <ArrowIcon className="w-3 h-3 text-slate-400" />
                            <span>{String(slot.arrivalTime).slice(0, 5)}</span>
                          </div>
                        </td>
                        <td className="py-3 px-4 font-medium text-slate-800">
                          <div className="inline-flex items-center gap-1.5">
                            <RouteIcon className="w-3.5 h-3.5 text-emerald-600" />
                            <span>{slot.routeName || '—'}</span>
                          </div>
                        </td>
                        <td className="py-3 px-4">
                          <span className="px-2 py-0.5 rounded-md bg-stone-100 border border-stone-200 text-[11px] font-medium text-slate-700">
                            {isOutbound ? t.outbound : t.inbound}
                          </span>
                        </td>
                        <td className="py-3 px-4 font-mono text-slate-700">
                          <span className="inline-flex items-center gap-1">
                            <Bus className="w-3.5 h-3.5 text-indigo-600" />
                            #{slot.busNumber ?? '—'}
                          </span>
                        </td>
                        <td className="py-3 px-4 text-slate-700">
                          <span className="inline-flex items-center gap-1.5 font-medium">
                            <User className="w-3.5 h-3.5 text-sky-600" />
                            {slot.driverName || '—'}
                          </span>
                        </td>
                        <td className="py-3 px-4">
                          <StatusBadge
                            isActive={slot.isActive}
                            activeText={t.active}
                            inactiveText={t.inactive}
                          />
                        </td>
                        {isAdmin && (
                          <td className="py-3 px-4 text-right rtl:text-left">
                            <RowActions
                              editTitle={t.editTripSlot}
                              deleteTitle={t.deleteTripSlot}
                              onEdit={() => openEditSlot(slot)}
                              onDelete={() => handleDeleteSlot(slot.id)}
                            />
                          </td>
                        )}
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
