import * as signalR from '@microsoft/signalr';
import { API_ORIGIN } from './request';
import { getAuthUser } from '../utils/authStorage';

export const CHAT_HUB_URL = `${API_ORIGIN}/chatHub`;

export const createChatHubConnection = () => {
  const authUser = getAuthUser();

  return new signalR.HubConnectionBuilder()
    .withUrl(CHAT_HUB_URL, {
      withCredentials: true,
      accessTokenFactory: () => authUser?.token || '',
    })
    .withAutomaticReconnect()
    .configureLogging(signalR.LogLevel.Warning)
    .build();
};

export const startConnection = async (connection) => {
  if (!connection || connection.state === signalR.HubConnectionState.Connected) return;
  await connection.start();
};
