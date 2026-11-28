import { useMemo } from 'react';
import { CalendarDays, Clock, Sparkles } from 'lucide-react';
import { useLanguage } from '../../../context/useLanguage';
import { useTableSearch } from '../../../hooks/useTableSearch';
import TableHeader from '../../common/TableHeader';
import RowActions from '../../common/RowActions';
import StatusBadge from '../../common/StatusBadge';

const CALENDAR_SEARCH_FIELDS = [(c) => c.name, (c) => c.startDate, (c) => c.endDate];

const DAY_PILLS = [
  { key: 'sunday', labelKey: 'daySun' },
  { key: 'monday', labelKey: 'dayMon' },
  { key: 'tuesday', labelKey: 'dayTue' },
  { key: 'wednesday', labelKey: 'dayWed' },
  { key: 'thursday', labelKey: 'dayThu' },
  { key: 'friday', labelKey: 'dayFri' },
  { key: 'saturday', labelKey: 'daySat' },
];

export default function CalendarsTable({
  calendars = [],
  templates = [],
  searchTerm = '',
  onManageTemplates,
  onGenerateTrips,
  onAddCalendar,
  onEditCalendar,
  onDeleteCalendar,
}) {
  const { t } = useLanguage();
  const filteredCalendars = useTableSearch(calendars, searchTerm, CALENDAR_SEARCH_FIELDS);

  const slotsCountByCalendar = useMemo(() => {
    const counts = {};
    templates.forEach((tpl) => {
      if (tpl.serviceCalendarId) {
        counts[tpl.serviceCalendarId] = (counts[tpl.serviceCalendarId] || 0) + 1;
      }
    });
    return counts;
  }, [templates]);

  return (
    <div className="overflow-x-auto">
      <TableHeader
        title={t.calendars}
        icon={CalendarDays}
        actionLabel={t.addCalendar}
        onAction={onAddCalendar}
        showAddIcon
      >
      </TableHeader>

      {filteredCalendars.length === 0 ? (
        <div className="p-8 text-center text-slate-500 text-sm">
          {t.noData}
        </div>
      ) : (
        <table className="w-full text-left rtl:text-right text-xs">
          <thead className="bg-stone-50 text-slate-500 uppercase font-bold tracking-wider border-b border-stone-200/80">
            <tr>
              <th className="py-3.5 px-4">{t.calendarName}</th>
              <th className="py-3.5 px-4">{t.dateRange}</th>
              <th className="py-3.5 px-4">{t.operatingDays}</th>
              <th className="py-3.5 px-4">{t.tripSlots}</th>
              <th className="py-3.5 px-4">{t.status}</th>
              <th className="py-3.5 px-4 text-right rtl:text-left">{t.actions}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-stone-100">
            {filteredCalendars.map((cal) => {
              const slotCount = slotsCountByCalendar[cal.id] || 0;
              return (
                <tr
                  key={cal.id}
                  onClick={() => onManageTemplates?.(cal)}
                  className="hover:bg-indigo-50/40 transition-colors cursor-pointer group"
                >
                  <td className="py-3.5 px-4 font-semibold text-slate-800 flex items-center gap-2.5">
                    <div className="p-2 bg-indigo-50 text-indigo-600 rounded-xl border border-indigo-100 group-hover:bg-indigo-600 group-hover:text-white transition-colors">
                      <CalendarDays className="w-4 h-4" />
                    </div>
                    <span className="group-hover:text-indigo-700 transition-colors">
                      {cal.name}
                    </span>
                  </td>

                  <td className="py-3.5 px-4 font-mono text-[11px] text-slate-600">
                    {String(cal.startDate).slice(0, 10)} {String(cal.endDate).slice(0, 10)}
                  </td>

                  <td className="py-3.5 px-4">
                    <div className="inline-flex items-center gap-1">
                      {DAY_PILLS.map(({ key, labelKey }) => {
                        const active = Boolean(cal[key]);
                        return (
                          <span
                            key={key}
                            className={`px-1.5 py-0.5 rounded text-[10px] font-bold border ${
                              active
                                ? 'bg-indigo-50 text-indigo-700 border-indigo-200'
                                : 'bg-stone-100/70 text-slate-400 border-stone-200/60'
                            }`}
                          >
                            {t[labelKey]}
                          </span>
                        );
                      })}
                    </div>
                  </td>

                  <td className="py-3.5 px-4">
                    <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-semibold bg-violet-50 text-violet-700 border border-violet-200">
                      <Clock className="w-3 h-3" />
                      <span>
                        {slotCount}
                      </span>
                    </span>
                  </td>

                  <td className="py-3.5 px-4">
                    <StatusBadge
                      isActive={cal.isActive}
                      activeText={t.active}
                      inactiveText={t.inactive}
                    />
                  </td>

                  <td
                    className="py-3.5 px-4 text-right rtl:text-left"
                    onClick={(e) => e.stopPropagation()}
                  >
                    <div className="inline-flex items-center justify-end gap-1">
                      <button
                        type="button"
                        onClick={() => onManageTemplates?.(cal)}
                        className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-semibold text-indigo-600 bg-indigo-50 hover:bg-indigo-100 border border-indigo-200/80 transition-colors cursor-pointer"
                      >
                        <Clock className="w-3.5 h-3.5" />
                        <span className="hidden lg:inline">{t.manageSlots}</span>
                      </button>

                      <RowActions
                        editTitle={t.editCalendar}
                        deleteTitle={t.deleteCalendar}
                        onEdit={onEditCalendar ? () => onEditCalendar(cal) : null}
                        onDelete={onDeleteCalendar ? () => onDeleteCalendar(cal.id) : null}
                      />
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      )}
    </div>
  );
}
