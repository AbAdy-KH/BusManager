import { API_ROUTES } from '../config/api.config';
import { fetchWithAuth, createCrudService } from './apiClient';

export const calendarService = createCrudService(API_ROUTES.CALENDARS);

export const fetchCalendars = calendarService.getAll;
export const fetchCalendarById = calendarService.getById;
export const createCalendar = calendarService.create;
export const updateCalendar = calendarService.update;
export const deleteCalendar = calendarService.remove;

export function generateCalendarTrips(calendarId, dateStr = null) {
  const query = dateStr ? `?date=${encodeURIComponent(dateStr)}` : '';
  return fetchWithAuth(`${API_ROUTES.CALENDARS.GENERATE(calendarId)}${query}`, {
    method: 'POST',
  });
}

export function fetchCalendarTemplates(calendarId = null) {
  if (calendarId) {
    return fetchWithAuth(API_ROUTES.CALENDAR_TEMPLATES.BY_CALENDAR(calendarId));
  }
  return fetchWithAuth(API_ROUTES.CALENDAR_TEMPLATES.ALL);
}

export function fetchCalendarTemplateById(id) {
  return fetchWithAuth(API_ROUTES.CALENDAR_TEMPLATES.BY_ID(id));
}

export function createCalendarTemplate(templateData) {
  return fetchWithAuth(API_ROUTES.CALENDAR_TEMPLATES.CREATE, {
    method: 'POST',
    body: templateData,
  });
}

export function updateCalendarTemplate(id, templateData) {
  return fetchWithAuth(API_ROUTES.CALENDAR_TEMPLATES.UPDATE(id), {
    method: 'PUT',
    body: templateData,
  });
}

export function deleteCalendarTemplate(id) {
  return fetchWithAuth(API_ROUTES.CALENDAR_TEMPLATES.DELETE(id), {
    method: 'DELETE',
  });
}
