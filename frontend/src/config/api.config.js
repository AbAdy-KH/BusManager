/**
 * Centralized API & Hub Routes Configuration
 */
// const port = 'http://localhost:5278';
const port = 'https://localhost:7148';


export const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || port;

export function getApiBaseUrl() {
  return API_BASE_URL.replace(/\/+$/, '');
}

export function getHubUrl(hubPath = '/trackingHub') {
  const base = getApiBaseUrl();
  const normalizedPath = hubPath.startsWith('/') ? hubPath : `/${hubPath}`;
  return `${base}${normalizedPath}`;
}

export const API_ROUTES = {
  AUTH: {
    LOGIN: '/api/auth/login',
    REGISTER: '/api/auth/register',
    REFRESH: '/api/auth/refresh',
    LOGOUT: '/api/auth/logout',
  },
  HUBS: {
    TRACKING: '/trackingHub',
  },
  BUSES: {
    ALL: '/api/bus',
    BY_ID: (id) => `/api/bus/${id}`,
    CREATE: '/api/bus/create',
    UPDATE: (id) => `/api/bus/${id}`,
    DELETE: (id) => `/api/bus/${id}`,
  },
  DRIVERS: {
    LIST: '/api/driver',
    BY_ID: (id) => `/api/driver/${id}`,
    CREATE: '/api/driver',
    UPDATE: (id) => `/api/driver/${id}`,
    DELETE: (id) => `/api/driver/${id}`,
  },
  TRIPS: {
    LIST: '/api/trip',
    MY: '/api/trip/my',
    BY_ID: (id) => `/api/trip/${id}`,
    CREATE: '/api/trip',
    UPDATE: (id) => `/api/trip/${id}`,
    DELETE: (id) => `/api/trip/${id}`,
    START: (id) => `/api/trip/${id}/start`,
    CANCEL_START: (id) => `/api/trip/${id}/cancel-start`,
    END: (id) => `/api/trip/${id}/end`,
  },
  STOPS: {
    ALL: '/api/stop',
    BY_ID: (id) => `/api/stop/${id}`,
    CREATE: '/api/stop',
    UPDATE: (id) => `/api/stop/${id}`,
    DELETE: (id) => `/api/stop/${id}`,
  },
  BUS_DRIVER: {
    ALL: '/api/BusDriver',
    ASSIGN: '/api/BusDriver/assign',
    BY_ID: (id) => `/api/BusDriver/${id}`,
    TODAY_DRIVER: (driverId) => `/api/BusDriver/today/driver/${driverId}`,
  },
  ROUTES: {
    ALL: '/api/route',
    BY_ID: (id) => `/api/route/${id}`,
    CREATE: '/api/route',
    UPDATE: (id) => `/api/route/${id}`,
    DELETE: (id) => `/api/route/${id}`,
  },
  ROUTE_STOPS: {
    ALL: '/api/RouteStop',
    BY_ROUTE: (routeId) => `/api/RouteStop/route/${routeId}`,
    BY_ID: (routeId, stopPointId) => `/api/RouteStop/${routeId}/${stopPointId}`,
    CREATE: '/api/RouteStop',
    UPDATE: (routeId, stopPointId) => `/api/RouteStop/${routeId}/${stopPointId}`,
    DELETE: (routeId, stopPointId) => `/api/RouteStop/${routeId}/${stopPointId}`,
  },
  CALENDARS: {
    ALL: '/api/ServiceCalendar',
    BY_ID: (id) => `/api/ServiceCalendar/${id}`,
    CREATE: '/api/ServiceCalendar',
    UPDATE: (id) => `/api/ServiceCalendar/${id}`,
    DELETE: (id) => `/api/ServiceCalendar/${id}`,
    GENERATE: (id) => `/api/ServiceCalendar/${id}/generate`,
  },
  CALENDAR_TEMPLATES: {
    ALL: '/api/CalendarTripTemplate',
    BY_CALENDAR: (calendarId) => `/api/CalendarTripTemplate/calendar/${calendarId}`,
    BY_ID: (id) => `/api/CalendarTripTemplate/${id}`,
    CREATE: '/api/CalendarTripTemplate',
    UPDATE: (id) => `/api/CalendarTripTemplate/${id}`,
    DELETE: (id) => `/api/CalendarTripTemplate/${id}`,
  },
};
