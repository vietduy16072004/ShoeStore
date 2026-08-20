import { Bot, Headphones, MessageCircle, RefreshCw, Search, Send, UserRound } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getChatMessages, getChatSessions } from '../../api/chatApi';
import { createChatHubConnection, startConnection } from '../../api/chatHub';
import ChatMessageContent from '../../components/chat/ChatMessageContent';
import Toast from '../../components/toast/Toast';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const formatDateTime = (value) => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';

  return new Intl.DateTimeFormat('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    day: '2-digit',
    month: '2-digit',
    year: '2-digit',
  }).format(date);
};

const normalizeSession = (session) => ({
  sessionId: valueOf(session, 'sessionId', 'SessionId'),
  customerName: valueOf(session, 'customerName', 'CustomerName') || 'Khách vãng lai',
  startedAt: valueOf(session, 'startedAt', 'StartedAt'),
  lastMessageAt: valueOf(session, 'lastMessageAt', 'LastMessageAt'),
  isBotActive: Boolean(valueOf(session, 'isBotActive', 'IsBotActive')),
  isAdminHandling: Boolean(valueOf(session, 'isAdminHandling', 'IsAdminHandling')),
  isActive: valueOf(session, 'isActive', 'IsActive') !== false,
  closedAt: valueOf(session, 'closedAt', 'ClosedAt'),
});

const normalizeMessage = (message) => ({
  id: valueOf(message, 'messageId', 'MessageId') || `${Date.now()}-${Math.random()}`,
  senderType: valueOf(message, 'senderType', 'SenderType') || 'System',
  content: valueOf(message, 'content', 'Content') || '',
  timestamp: valueOf(message, 'timestamp', 'Timestamp') || new Date().toISOString(),
});

const senderMeta = {
  Customer: { label: 'Khách hàng', className: 'mr-auto bg-white text-slate-800 border border-slate-200', Icon: UserRound },
  AI: { label: 'AI', className: 'mr-auto bg-indigo-50 text-indigo-950 border border-indigo-100', Icon: Bot },
  Admin: { label: 'Admin', className: 'ml-auto bg-slate-950 text-white', Icon: Headphones },
  System: { label: 'Hệ thống', className: 'mx-auto bg-amber-50 text-amber-900 border border-amber-200', Icon: MessageCircle },
};

const ChatPage = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  const [sessions, setSessions] = useState([]);
  const [selectedSessionId, setSelectedSessionId] = useState(searchParams.get('sessionId') || '');
  const [messages, setMessages] = useState([]);
  const [draft, setDraft] = useState('');
  const [search, setSearch] = useState('');
  const [loadingSessions, setLoadingSessions] = useState(true);
  const [loadingMessages, setLoadingMessages] = useState(false);
  const [sending, setSending] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const sessionConnectionRef = useRef(null);
  const selectedSessionIdRef = useRef(selectedSessionId);
  const bottomRef = useRef(null);

  const selectedSession = useMemo(
    () => sessions.find((session) => String(session.sessionId) === String(selectedSessionId)),
    [sessions, selectedSessionId],
  );

  const filteredSessions = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return sessions;

    return sessions.filter((session) =>
      `${session.customerName} ${session.sessionId}`.toLowerCase().includes(keyword),
    );
  }, [search, sessions]);

  const loadSessions = useCallback(async () => {
    setLoadingSessions(true);

    try {
      const data = await getChatSessions();
      const normalized = (data || []).map(normalizeSession);
      setSessions(normalized);

      const requestedSessionId = new URLSearchParams(window.location.search).get('sessionId');
      const currentSessionId = selectedSessionIdRef.current;
      const currentSessionExists = normalized.some((session) => String(session.sessionId) === String(currentSessionId));
      const requestedSessionExists = normalized.some((session) => String(session.sessionId) === String(requestedSessionId));

      if (currentSessionId && currentSessionExists) {
        setSelectedSessionId(currentSessionId);
      } else if (requestedSessionId && requestedSessionExists) {
        selectedSessionIdRef.current = requestedSessionId;
        setSelectedSessionId(requestedSessionId);
      } else if (normalized.length > 0) {
        selectedSessionIdRef.current = normalized[0].sessionId;
        setSelectedSessionId(normalized[0].sessionId);
      } else {
        selectedSessionIdRef.current = '';
        setSelectedSessionId('');
      }
    } catch (error) {
      setToast({ message: error.message || 'Không tải được danh sách phiên chat.', type: 'error' });
    } finally {
      setLoadingSessions(false);
    }
  }, []);

  useEffect(() => {
    const timerId = window.setTimeout(loadSessions, 0);
    return () => window.clearTimeout(timerId);
  }, [loadSessions]);

  useEffect(() => {
    const handleAdminNotify = () => loadSessions();

    window.addEventListener('chat-admin-notify', handleAdminNotify);
    window.addEventListener('focus', handleAdminNotify);

    return () => {
      window.removeEventListener('chat-admin-notify', handleAdminNotify);
      window.removeEventListener('focus', handleAdminNotify);
    };
  }, [loadSessions]);

  useEffect(() => {
    if (!selectedSessionId) {
      return undefined;
    }

    setSearchParams({ sessionId: selectedSessionId }, { replace: true });

    let ignore = false;
    const connection = createChatHubConnection();
    sessionConnectionRef.current?.stop();
    sessionConnectionRef.current = connection;

    connection.on('ReceiveMessage', (senderType, content) => {
      if (ignore) return;
      setMessages((current) => [
        ...current,
        {
          id: `${Date.now()}-${Math.random()}`,
          senderType,
          content,
          timestamp: new Date().toISOString(),
        },
      ]);
      loadSessions();
    });

    const initializeSession = async () => {
      setLoadingMessages(true);

      try {
        const history = await getChatMessages(selectedSessionId);
        if (!ignore) setMessages((history || []).map(normalizeMessage));

        await startConnection(connection);
        await connection.invoke('JoinSession', selectedSessionId);
      } catch (error) {
        if (!ignore) {
          setMessages([]);
          setToast({ message: error.message || 'Không tải được lịch sử chat.', type: 'error' });
        }
      } finally {
        if (!ignore) setLoadingMessages(false);
      }
    };

    initializeSession();

    return () => {
      ignore = true;
      connection.stop();
      if (sessionConnectionRef.current === connection) sessionConnectionRef.current = null;
    };
  }, [loadSessions, selectedSessionId, setSearchParams]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  const handleSelectSession = (sessionId) => {
    selectedSessionIdRef.current = sessionId;
    setSelectedSessionId(sessionId);
    setSearchParams({ sessionId }, { replace: true });
    setMessages([]);
    setDraft('');
  };

  const handleSend = async () => {
    const content = draft.trim();
    if (!content || !selectedSessionId || selectedSession?.isActive === false) return;

    setSending(true);
    setDraft('');

    try {
      const connection = sessionConnectionRef.current;
      await startConnection(connection);
      await connection.invoke('JoinSession', selectedSessionId);
      await connection.invoke('SendMessage', selectedSessionId, 'Admin', content);
      setSessions((current) => current.map((session) => (
        String(session.sessionId) === String(selectedSessionId)
          ? {
              ...session,
              isBotActive: false,
              isAdminHandling: true,
              lastMessageAt: new Date().toISOString(),
            }
          : session
      )));
      await loadSessions();
    } catch (error) {
      setDraft(content);
      setToast({ message: error.message || 'Không gửi được tin nhắn.', type: 'error' });
    } finally {
      setSending(false);
    }
  };

  const handleKeyDown = (event) => {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      handleSend();
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Chăm sóc khách hàng</p>
          <h1 className="mt-1 text-3xl font-black">Quản lý chat</h1>
        </div>
        <button
          type="button"
          onClick={loadSessions}
          className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-black text-slate-700 transition hover:border-slate-950 hover:text-slate-950"
        >
          <RefreshCw className="h-4 w-4" />
          Tải lại
        </button>
      </div>

      <div className="grid h-[calc(100vh-15rem)] min-h-[560px] max-h-[680px] grid-cols-1 gap-5 xl:grid-cols-[360px_minmax(0,1fr)]">
        <aside className="flex min-h-0 flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="shrink-0 border-b border-slate-200 p-4">
            <label className="relative block">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 text-sm font-semibold outline-none transition focus:border-slate-950"
                placeholder="Tìm khách hoặc mã phiên"
              />
            </label>
          </div>

          <div className="min-h-0 flex-1 overflow-y-auto">
            {loadingSessions ? (
              <div className="p-6 text-center text-sm font-semibold text-slate-500">Đang tải phiên chat...</div>
            ) : filteredSessions.length ? (
              filteredSessions.map((session) => (
                <button
                  key={session.sessionId}
                  type="button"
                  onClick={() => handleSelectSession(session.sessionId)}
                  className={`block min-h-[120px] w-full border-b border-slate-100 p-4 text-left transition hover:bg-slate-50 ${
                    String(selectedSessionId) === String(session.sessionId) ? 'bg-indigo-50' : 'bg-white'
                  }`}
                >
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-black text-slate-950">{session.customerName}</p>
                      <p className="mt-1 truncate text-xs font-semibold text-slate-500">{session.sessionId}</p>
                    </div>
                    <span className={`shrink-0 whitespace-nowrap rounded-full px-2.5 py-1 text-xs font-black ${
                      !session.isActive
                        ? 'bg-slate-100 text-slate-500'
                        : session.isAdminHandling
                          ? 'bg-indigo-50 text-indigo-700'
                          : session.isBotActive
                            ? 'bg-emerald-50 text-emerald-700'
                            : 'bg-amber-50 text-amber-700'
                    }`}
                    >
                      {!session.isActive
                        ? 'Đã đóng'
                        : session.isAdminHandling
                          ? 'Admin đang hỗ trợ'
                          : session.isBotActive ? 'AI đang chat' : 'Cần admin'}
                    </span>
                  </div>
                  <p className="mt-3 text-xs font-semibold text-slate-500">Cập nhật: {formatDateTime(session.lastMessageAt)}</p>
                </button>
              ))
            ) : (
              <div className="p-6 text-center text-sm font-semibold text-slate-500">Chưa có phiên chat.</div>
            )}
          </div>
        </aside>

        <section className="flex min-h-0 flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          {selectedSession ? (
            <>
              <header className="shrink-0 border-b border-slate-200 px-5 py-4">
                <div className="flex flex-col justify-between gap-3 md:flex-row md:items-center">
                  <div>
                    <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Phiên tư vấn</p>
                    <h2 className="mt-1 text-2xl font-black text-slate-950">{selectedSession.customerName}</h2>
                    <p className="mt-1 text-xs font-semibold text-slate-500">{selectedSession.sessionId}</p>
                  </div>
                  <span className={`w-fit whitespace-nowrap rounded-full px-3 py-1.5 text-sm font-black ${
                    !selectedSession.isActive
                      ? 'bg-slate-100 text-slate-500'
                      : selectedSession.isAdminHandling
                        ? 'bg-indigo-50 text-indigo-700'
                        : selectedSession.isBotActive
                          ? 'bg-emerald-50 text-emerald-700'
                          : 'bg-amber-50 text-amber-700'
                  }`}
                  >
                    {!selectedSession.isActive
                      ? `Phiên đã đóng${selectedSession.closedAt ? ` lúc ${formatDateTime(selectedSession.closedAt)}` : ''}`
                      : selectedSession.isAdminHandling
                        ? 'Admin đang hỗ trợ'
                        : selectedSession.isBotActive
                          ? 'Bot vẫn đang hỗ trợ'
                          : 'Đang chờ nhân viên'}
                  </span>
                </div>
              </header>

              <div className="min-h-0 flex-1 space-y-3 overflow-y-auto bg-slate-50 px-5 py-4">
                {loadingMessages ? (
                  <div className="rounded-xl bg-white p-6 text-center text-sm font-semibold text-slate-500">Đang tải lịch sử chat...</div>
                ) : messages.length ? (
                  messages.map((message) => {
                    const meta = senderMeta[message.senderType] || senderMeta.System;
                    const Icon = meta.Icon;

                    return (
                      <article key={message.id} className={`max-w-[78%] rounded-2xl px-4 py-3 shadow-sm ${meta.className}`}>
                        <div className="mb-1 flex items-center gap-1.5 text-[11px] font-black uppercase opacity-75">
                          <Icon className="h-3.5 w-3.5" />
                          {meta.label}
                          <span className="font-semibold normal-case">{formatDateTime(message.timestamp)}</span>
                        </div>
                        <ChatMessageContent content={message.content} interactiveCards={false} />
                      </article>
                    );
                  })
                ) : (
                  <div className="rounded-xl bg-white p-5 text-center text-sm font-semibold text-slate-500">Phiên này chưa có tin nhắn.</div>
                )}
                <div ref={bottomRef} />
              </div>

              <div className="shrink-0 border-t border-slate-200 bg-white p-3">
                <div className="flex items-end gap-3">
                  <textarea
                    value={draft}
                    onChange={(event) => setDraft(event.target.value)}
                    onKeyDown={handleKeyDown}
                    rows={1}
                    disabled={!selectedSession.isActive}
                    className="max-h-28 min-h-11 flex-1 resize-none rounded-xl border border-slate-300 px-4 py-2.5 text-sm font-semibold outline-none transition focus:border-slate-950"
                    placeholder={selectedSession.isActive ? 'Nhập phản hồi cho khách hàng...' : 'Phiên chat đã đóng.'}
                  />
                  <button
                    type="button"
                    onClick={handleSend}
                    disabled={!draft.trim() || sending || !selectedSession.isActive}
                    className="inline-flex h-11 shrink-0 items-center gap-2 rounded-xl bg-slate-950 px-5 text-sm font-black text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-300"
                  >
                    <Send className="h-4 w-4" />
                    Gửi
                  </button>
                </div>
              </div>
            </>
          ) : (
            <div className="flex flex-1 items-center justify-center p-8 text-center">
              <div>
                <MessageCircle className="mx-auto h-12 w-12 text-slate-300" />
                <h2 className="mt-4 text-xl font-black text-slate-950">Chọn một phiên chat</h2>
                <p className="mt-2 text-sm font-semibold text-slate-500">Admin có thể xem lịch sử và phản hồi trực tiếp cho khách hàng tại đây.</p>
              </div>
            </div>
          )}
        </section>
      </div>
    </section>
  );
};

export default ChatPage;
