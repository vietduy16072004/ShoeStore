import { requestJson } from './request';

export const getChatSessions = () => requestJson('/Chat/sessions');

export const getCurrentChatSession = () => requestJson('/Chat/current-session');

export const startNewChatSession = () => requestJson('/Chat/start-new-session', { method: 'POST' });

export const getChatMessages = (sessionId) => requestJson(`/Chat/${sessionId}/messages`);
