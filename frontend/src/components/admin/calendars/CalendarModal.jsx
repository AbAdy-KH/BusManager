import Modal from '../../common/Modal';
import { useCalendarForm } from '../../../hooks/forms/useCalendarForm';
import { Calendar, CalendarDays } from 'lucide-react';

const WEEK_DAYS = [
  { key: 'sunday', labelKey: 'daySun' },
  { key: 'monday', labelKey: 'dayMon' },
  { key: 'tuesday', labelKey: 'dayTue' },
  { key: 'wednesday', labelKey: 'dayWed' },
  { key: 'thursday', labelKey: 'dayThu' },
  { key: 'friday', labelKey: 'dayFri' },
  { key: 'saturday', labelKey: 'daySat' },
];

export default function CalendarModal({
  isOpen,
  onClose,
  onSuccess,
  calendar = null,
}) {
  const {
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
  } = useCalendarForm({ isOpen, calendar, onSuccess, onClose });

  if (!isOpen) return null;

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title={isEdit ? t.editCalendar : t.addCalendar}
      icon={CalendarDays}
      error={error}
      isSubmitting={submitting}
      onSubmit={handleSubmit}
      submitText={t.saveCalendar || t.save}
    >
      <div>
        <label className="block text-xs font-semibold text-slate-700 mb-1.5 flex items-center gap-1.5">
          <CalendarDays className="w-3.5 h-3.5 text-indigo-600" />
          <span>{t.calendarName}</span>
          <span className="text-rose-500">*</span>
        </label>
        <input
          type="text"
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="e.g. Fall Semester (Sun - Thu)"
          required
          className="w-full px-3 py-2 bg-stone-50 border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500 shadow-xs"
        />
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
        <div>
          <label className="block text-xs font-semibold text-slate-700 mb-1.5 flex items-center gap-1.5">
            <Calendar className="w-3.5 h-3.5 text-emerald-600" />
            <span>{t.startDate}</span>
            <span className="text-rose-500">*</span>
          </label>
          <input
            type="date"
            value={startDate}
            onChange={(e) => setStartDate(e.target.value)}
            required
            className="w-full px-3 py-2 bg-stone-50 border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500 font-mono shadow-xs"
          />
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-700 mb-1.5 flex items-center gap-1.5">
            <Calendar className="w-3.5 h-3.5 text-amber-600" />
            <span>{t.endDate}</span>
            <span className="text-rose-500">*</span>
          </label>
          <input
            type="date"
            value={endDate}
            onChange={(e) => setEndDate(e.target.value)}
            required
            className="w-full px-3 py-2 bg-stone-50 border border-stone-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-indigo-500 font-mono shadow-xs"
          />
        </div>
      </div>

      <div>
        <label className="block text-xs font-semibold text-slate-700 mb-1.5">
          {t.operatingDays} <span className="text-rose-500">*</span>
        </label>
        <div className="grid grid-cols-7 gap-1.5">
          {WEEK_DAYS.map(({ key, labelKey }) => {
            const active = Boolean(days[key]);
            return (
              <button
                key={key}
                type="button"
                onClick={() => toggleDay(key)}
                className={`py-2 px-1 rounded-xl border text-[11px] font-bold transition-all cursor-pointer text-center ${
                  active
                    ? 'bg-indigo-600 border-indigo-600 text-white shadow-xs'
                    : 'bg-stone-50 border-stone-200 text-slate-500 hover:bg-stone-100'
                }`}
              >
                {t[labelKey]}
              </button>
            );
          })}
        </div>
      </div>

      <div>
        <label className="block text-xs font-semibold text-slate-700 mb-1.5">
          {t.status}
        </label>
        <div className="grid grid-cols-2 gap-2">
          <button
            type="button"
            onClick={() => setIsActive(true)}
            className={`py-2 px-3 rounded-xl border text-xs font-semibold transition-all cursor-pointer text-center ${
              isActive
                ? 'bg-emerald-50 border-emerald-400 text-emerald-700 shadow-xs'
                : 'bg-white border-stone-200 text-slate-600 hover:bg-stone-50'
            }`}
          >
            {t.active}
          </button>
          <button
            type="button"
            onClick={() => setIsActive(false)}
            className={`py-2 px-3 rounded-xl border text-xs font-semibold transition-all cursor-pointer text-center ${
              !isActive
                ? 'bg-rose-50 border-rose-400 text-rose-700 shadow-xs'
                : 'bg-white border-stone-200 text-slate-600 hover:bg-stone-50'
            }`}
          >
            {t.inactive}
          </button>
        </div>
      </div>
    </Modal>
  );
}
