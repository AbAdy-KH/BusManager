import { useLanguage } from '../../context/useLanguage';

export default function TripStatusFilterBar({ statusFilter, onChange, counts }) {
  const { t } = useLanguage();

  const pills = [
    { key: 'all', label: t.allTrips || 'All Trips', count: counts.all },
    { key: 'inprogress', label: t.statusInProgress || 'In Progress', count: counts.inprogress, dot: 'bg-sky-500' },
    { key: 'scheduled', label: t.statusScheduled || 'Scheduled', count: counts.scheduled, dot: 'bg-amber-400' },
    { key: 'completed', label: t.statusCompleted || 'Completed', count: counts.completed, dot: 'bg-emerald-500' },
  ];

  return (
    <div className="px-4 py-2.5 bg-white border-b border-stone-200/80 flex flex-wrap items-center gap-1.5">
      {pills.map((pill) => {
        const isActive = statusFilter === pill.key;
        return (
          <button
            key={pill.key}
            type="button"
            onClick={() => onChange(pill.key)}
            className={`inline-flex items-center gap-1.5 px-3 py-1 rounded-lg text-xs font-medium border transition-colors cursor-pointer ${
              isActive
                ? 'bg-slate-800 text-white border-slate-800'
                : 'bg-white text-slate-600 border-stone-200 hover:bg-stone-50 hover:text-slate-900'
            }`}
          >
            {pill.dot && (
              <span
                className={`w-1.5 h-1.5 rounded-full ${
                  isActive ? 'bg-white' : pill.dot
                }`}
              />
            )}
            <span>{pill.label}</span>
            <span
              className={`text-[10px] font-mono px-1.5 rounded-md ${
                isActive ? 'bg-white/15 text-white' : 'bg-stone-100 text-slate-500'
              }`}
            >
              {pill.count}
            </span>
          </button>
        );
      })}
    </div>
  );
}
