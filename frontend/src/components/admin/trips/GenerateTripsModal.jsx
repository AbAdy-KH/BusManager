import Modal from '../../common/Modal';
import { useGenerateTripsForm } from '../../../hooks/forms/useGenerateTripsForm';
import { Calendar, Sparkles, CheckCircle2, AlertTriangle } from 'lucide-react';

export default function GenerateTripsModal({
  isOpen,
  onClose,
  calendars = [],
  initialCalendarId = '',
  defaultDate = '',
  onGenerated,
}) {
  const {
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
  } = useGenerateTripsForm({
    isOpen,
    calendars,
    initialCalendarId,
    defaultDate,
    onGenerated,
  });

  if (!isOpen) return null;

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title={t.generateTripsModalTitle}
      icon={Sparkles}
      error={error}
      isSubmitting={submitting}
      onSubmit={handleSubmit}
      submitText={submitting ? t.generating : t.generateBtn}
    >
      {result && (
        <div className="p-3 bg-emerald-50 border border-emerald-200 rounded-xl text-xs text-emerald-800 space-y-1">
          <div className="font-bold flex items-center gap-1.5">
            <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
            <span>{result.message}</span>
          </div>
          <div className="text-[11px] text-emerald-700 pl-5 rtl:pl-0 rtl:pr-5">
            Generated: <strong>{result.generatedTripsCount}</strong> • Skipped duplicates:{' '}
            <strong>{result.skippedTripsCount}</strong> • New driver assignments:{' '}
            <strong>{result.createdAssignmentsCount}</strong>
          </div>
        </div>
      )}

      <div>
        <label className="block text-xs font-semibold text-slate-700 mb-1.5 flex items-center gap-1.5">
          <Calendar className="w-3.5 h-3.5 text-indigo-600" />
          <span>{t.selectCalendar}</span>
          <span className="text-rose-500">*</span>
        </label>
        <select
          value={calendarId}
          onChange={(e) => setCalendarId(e.target.value)}
          required
          className="w-full px-3 py-2 bg-stone-50 border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500 shadow-xs cursor-pointer"
        >
          <option value="">-- {t.selectCalendar} --</option>
          {(activeCalendars.length > 0 ? activeCalendars : calendars).map((c) => (
            <option key={c.id} value={c.id}>
              {c.name} ({String(c.startDate).slice(0, 10)} → {String(c.endDate).slice(0, 10)})
            </option>
          ))}
        </select>
      </div>

      <div>
        <label className="block text-xs font-semibold text-slate-700 mb-1.5 flex items-center gap-1.5">
          <Calendar className="w-3.5 h-3.5 text-emerald-600" />
          <span>{t.targetDate}</span>
          <span className="text-rose-500">*</span>
        </label>
        <input
          type="date"
          value={targetDate}
          onChange={(e) => setTargetDate(e.target.value)}
          required
          className="w-full px-3 py-2 bg-stone-50 border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500 font-mono shadow-xs"
        />
      </div>

      {dateWarning && (
        <div className="p-2.5 bg-amber-50 border border-amber-200 rounded-xl text-[11px] text-amber-800 flex items-start gap-2">
          <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
          <span>{dateWarning}</span>
        </div>
      )}
    </Modal>
  );
}
