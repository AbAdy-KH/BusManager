import * as signalR from '@microsoft/signalr';
import { getHubUrl, API_ROUTES } from '../config/api.config';
import { getValidAccessToken } from './authService';

/**
 * Creates and configures a standard SignalR Hub Connection.
 */
function createHubConnection() {
  return new signalR.HubConnectionBuilder()
    .withUrl(getHubUrl(API_ROUTES.HUBS.TRACKING), {
      accessTokenFactory: async () => (await getValidAccessToken()) || '',
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .configureLogging(signalR.LogLevel.Warning)
    .build();
}

/**
 * Starts tracking stream for Admins.
 */
export async function startAdminTracking({ onLocationReceived, onStatusChange }) {
  const connection = createHubConnection();

  const updateStatus = (status) => onStatusChange?.(status);

  // Bind connection status hooks
  connection.onreconnecting(() => updateStatus('connecting'));
  connection.onreconnected(async () => {
    updateStatus('connected');
    await connection.invoke('JoinAdminGroup').catch(console.error);
  });
  connection.onclose(() => updateStatus('disconnected'));

  // Bind location handler
  if (onLocationReceived) {
    connection.on('ReceiveBusLocation', (loc) => {
      const busId = String(loc?.busId ?? loc?.BusId ?? '');
      const busNumber = loc?.busNumber ?? loc?.BusNumber ?? null;
      const plateNumber = loc?.plateNumber ?? loc?.PlateNumber ?? null;
      const driverName = loc?.driverName ?? loc?.DriverName ?? null;
      const latitude = Number(loc?.latitude ?? loc?.Latitude);
      const longitude = Number(loc?.longitude ?? loc?.Longitude);
      const timestampUtc = loc?.timestampUtc ?? loc?.TimestampUtc ?? null;

      if (busId && !isNaN(latitude) && !isNaN(longitude) && (latitude !== 0 || longitude !== 0)) {
        onLocationReceived({
          busId,
          busNumber,
          plateNumber,
          driverName,
          latitude,
          longitude,
          timestamp: timestampUtc
            ? new Date(timestampUtc).toLocaleTimeString()
            : new Date().toLocaleTimeString(),
        });
      }
    });
  }

  updateStatus('connecting');
  await connection.start();
  await connection.invoke('JoinAdminGroup');
  updateStatus('connected');

  return {
    connection,
    stop: async () => {
      await connection.stop().catch(() => {});
      updateStatus('disconnected');
    },
  };
}

/**
 * Sends driver location updates sequentially, safely managing connection initialization.
 */
let driverConnection = null;
let connectionPromise = null;

async function getDriverConnection() {
  if (
    driverConnection?.state === signalR.HubConnectionState.Connected ||
    driverConnection?.state === signalR.HubConnectionState.Reconnecting
  ) {
    return driverConnection;
  }

  // Prevent multiple concurrent .start() calls (race condition)
  if (!connectionPromise) {
    driverConnection = createHubConnection();
    connectionPromise = driverConnection
      .start()
      .then(() => driverConnection)
      .finally(() => {
        connectionPromise = null;
      });
  }

  return connectionPromise;
}

export async function sendDriverLocation(location) {
  const connection = await getDriverConnection();
  await connection.invoke('SendBusLocation', {
    latitude: Number(location.latitude),
    longitude: Number(location.longitude),
  });
}

export async function closeDriverConnection() {
  if (driverConnection) {
    await driverConnection.stop().catch(() => {});
    driverConnection = null;
  }
}