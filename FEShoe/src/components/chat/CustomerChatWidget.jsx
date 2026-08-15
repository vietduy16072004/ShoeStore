import { Bot, Headphones, MessageCircle, RefreshCw, Send, UserRound, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { getChatMessages, getCurrentChatSession, startNewChatSession } from '../../api/chatApi';
import { createChatHubConnection, startConnection } from '../../api/chatHub';
import { getAuthUser } from '../../utils/authStorage';
import { isCustomerRole } from '../../utils/adminPermissions';
import ChatMessageContent from './ChatMessageContent';

const SESSION_KEY = 'beshoe_chat_session_id';
const USER_SESSION_KEY_PREFIX = 'beshoe_chat_session_id_';

const makeGuid = () => {
  if (globalThis.crypto?.randomUUID) return globalThis.crypto.randomUUID();

  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (char) => {
    const random = (Math.random() * 16) | 0;
    const value = char === 'x' ? random : (random & 0x3) | 0x8;
    return value.toString(16);
  });
};

const createAnonymousSessionId = () => {
  const next = makeGuid();
  localStorage.setItem(SESSION_KEY, next);
  return next;
};

const getStoredSessionId = () => {
  const current = localStorage.getItem(SESSION_KEY);
  if (current) return current;

  return createAnonymousSessionId();
};

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const getSessionIdFromResponse = (session) => valueOf(session, 'sessionId', 'SessionId');

const getUserChatSessionKey = (user) => `${USER_SESSION_KEY_PREFIX}${user.userId || user.username}`;

const normalizeMessage = (message) => ({
  id: valueOf(message, 'messageId', 'MessageId') || `${Date.now()}-${Math.random()}`,
  senderType: valueOf(message, 'senderType', 'SenderType') || 'System',
  content: valueOf(message, 'content', 'Content') || '',
  timestamp: valueOf(message, 'timestamp', 'Timestamp') || new Date().toISOString(),
});

const senderMeta = {
  Customer: { label: 'Bạn', className: 'ml-auto bg-slate-950 text-white', Icon: UserRound },
  AI: { label: 'Trợ lý AI', className: 'mr-auto bg-white text-slate-800 border border-slate-200', Icon: Bot },
  Admin: { label: 'Nhân viên', className: 'mr-auto bg-indigo-50 text-indigo-950 border border-indigo-100', Icon: Headphones },
  System: { label: 'Hệ thống', className: 'mx-auto bg-amber-50 text-amber-900 border border-amber-200', Icon: MessageCircle },
};

const CustomerChatWidget = () => {
  const location = useLocation();
  const [open, setOpen] = useState(false);
  const [sessionId, setSessionId] = useState('');
  const [messages, setMessages] = useState([]);
  const [draft, setDraft] = useState('');
  const [status, setStatus] = useState('connecting');
  const [error, setError] = useState('');
  const [unreadCount, setUnreadCount] = useState(0);
  const [user, setUser] = useState(() => getAuthUser());
  const [resetting, setResetting] = useState(false);
  const [sessionVersion, setSessionVersion] = useState(0);
  const connectionRef = useRef(null);
  const openRef = useRef(open);
  const bottomRef = useRef(null);

  const isCatalogChatRoute =
    location.pathname === '/' ||
    location.pathname === '/events' ||
    location.pathname === '/products' ||
    location.pathname.startsWith('/products/');
  const shouldHide = !isCatalogChatRoute || Boolean(user?.role && !isCustomerRole(user.role));

  useEffect(() => {
    openRef.current = open;
  }, [open]);

  useEffect(() => {
    const syncUser = () => setUser(getAuthUser());

    window.addEventListener('auth-change', syncUser);
    window.addEventListener('storage', syncUser);

    return () => {
      window.removeEventListener('auth-change', syncUser);
      window.removeEventListener('storage', syncUser);
    };
  }, []);

  useEffect(() => {
    if (shouldHide) return undefined;

    let ignore = false;
    let connection = null;

    const resolveSessionId = async () => {
      const latestUser = getAuthUser();

      if (!latestUser?.token) {
        return getStoredSessionId();
      }

      const key = getUserChatSessionKey(latestUser);
      const currentSession = await getCurrentChatSession();
      const nextSessionId = getSessionIdFromResponse(currentSession);

      if (nextSessionId) {
        localStorage.setItem(key, nextSessionId);
        return nextSessionId;
      }

      return localStorage.getItem(key) || '';
    };

    const initialize = async () => {
      try {
        setError('');
        setStatus('connecting');
        setMessages([]);
        setUnreadCount(0);

        const nextSessionId = await resolveSessionId();
        if (!nextSessionId) throw new Error('Không xác định được phiên chat.');
        if (!ignore) setSessionId(nextSessionId);

        connection = createChatHubConnection();
        connectionRef.current = connection;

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

          if (!openRef.current && senderType !== 'Customer') {
            setUnreadCount((current) => current + 1);
          }
        });

        const history = await getChatMessages(nextSessionId);
        if (!ignore) setMessages((history || []).map(normalizeMessage));

        await startConnection(connection);
        await connection.invoke('JoinSession', nextSessionId);
        if (!ignore) setStatus('connected');
      } catch (connectError) {
        if (!ignore) {
          setStatus('disconnected');
          setError(connectError.message || 'Không thể kết nối khung chat.');
        }
      }
    };

    initialize();

    return () => {
      ignore = true;
      connection?.stop();
      connectionRef.current = null;
    };
  }, [user?.token, user?.userId, user?.username, shouldHide, sessionVersion]);

  useEffect(() => {
    if (open) bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, open]);

  const handleStartNewChat = async () => {
    const confirmed = window.confirm('Bắt đầu cuộc trò chuyện mới? Lịch sử cũ vẫn được lưu nhưng khung chat sẽ chuyển sang phiên mới.');
    if (!confirmed) return;

    setResetting(true);
    setError('');
    setDraft('');
    setMessages([]);
    setUnreadCount(0);
    setStatus('connecting');

    try {
      await connectionRef.current?.stop();

      if (user?.token) {
        const nextSession = await startNewChatSession();
        const nextSessionId = getSessionIdFromResponse(nextSession);

        if (!nextSessionId) {
          throw new Error('Không tạo được phiên chat mới.');
        }

        localStorage.setItem(getUserChatSessionKey(user), nextSessionId);
        setSessionId(nextSessionId);
      } else {
        setSessionId(createAnonymousSessionId());
      }

      setOpen(true);
      setSessionVersion((current) => current + 1);
    } catch (resetError) {
      setStatus('disconnected');
      setError(resetError.message || 'Không thể bắt đầu cuộc trò chuyện mới.');
    } finally {
      setResetting(false);
    }
  };

  const handleSend = async () => {
    const content = draft.trim();
    if (!content || !sessionId) return;

    setDraft('');
    setError('');

    try {
      const connection = connectionRef.current;
      await startConnection(connection);
      await connection.invoke('JoinSession', sessionId);
      await connection.invoke('SendMessage', sessionId, 'Customer', content);
      setStatus('connected');
    } catch (sendError) {
      setDraft(content);
      setStatus('disconnected');
      setError(sendError.message || 'Không gửi được tin nhắn.');
    }
  };

  const handleKeyDown = (event) => {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      handleSend();
    }
  };

  if (shouldHide) return null;

  return (
    <div className="fixed bottom-4 right-4 z-50 max-sm:left-4">
      {open && (
        <section
          className="mb-3 flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"
          style={{ width: 'min(420px, calc(100vw - 2rem))', height: 'min(620px, calc(100vh - 6rem))' }}
        >
          <header className="flex items-center justify-between bg-slate-950 px-4 py-3 text-white">
            <div className="flex items-center gap-3">
              <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-white text-slate-950">
                <Headphones className="h-5 w-5" />
              </span>
              <div>
                <h2 className="text-sm font-black">Tư vấn Shoe Store</h2>
                <p className="text-xs font-semibold text-slate-300">
                  {status === 'connected' ? 'Đang kết nối trực tiếp' : 'Đang kết nối...'}
                </p>
              </div>
            </div>
            <div className="flex items-center gap-1">
              <button
                type="button"
                onClick={handleStartNewChat}
                disabled={resetting}
                className="flex h-9 w-9 items-center justify-center rounded-lg text-slate-200 transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-50"
                aria-label="Bắt đầu cuộc trò chuyện mới"
                title="Bắt đầu cuộc trò chuyện mới"
              >
                <RefreshCw className={`h-4 w-4 ${resetting ? 'animate-spin' : ''}`} />
              </button>
              <button
                type="button"
                onClick={() => setOpen(false)}
                className="flex h-9 w-9 items-center justify-center rounded-lg text-slate-200 transition hover:bg-slate-800"
                aria-label="Đóng khung chat"
              >
                <X className="h-5 w-5" />
              </button>
            </div>
          </header>

          <div className="flex-1 space-y-3 overflow-y-auto bg-slate-50 px-4 py-4">
            <div className="rounded-xl border border-slate-200 bg-white p-3 text-sm font-semibold leading-6 text-slate-700">
              Chào {user?.fullname || 'bạn'}, shop có thể tư vấn mẫu giày, size và chương trình giảm giá. Bạn cần gặp nhân viên thì nhắn “nhân viên” nhé.
            </div>

            {messages.map((message) => {
              const meta = senderMeta[message.senderType] || senderMeta.System;
              const Icon = meta.Icon;

              return (
                <div key={message.id} className={`max-w-[88%] rounded-2xl px-3 py-2 shadow-sm ${meta.className}`}>
                  <div className="mb-1 flex items-center gap-1.5 text-[11px] font-black uppercase opacity-75">
                    <Icon className="h-3.5 w-3.5" />
                    {meta.label}
                  </div>
                  <ChatMessageContent content={message.content} />
                </div>
              );
            })}
            <div ref={bottomRef} />
          </div>

          {error && <div className="border-t border-red-100 bg-red-50 px-4 py-2 text-xs font-bold text-red-700">{error}</div>}

          <div className="border-t border-slate-200 bg-white p-3">
            <div className="flex items-end gap-2">
              <textarea
                value={draft}
                onChange={(event) => setDraft(event.target.value)}
                onKeyDown={handleKeyDown}
                rows={1}
                className="max-h-24 min-h-11 flex-1 resize-none rounded-xl border border-slate-300 px-3 py-2.5 text-sm font-semibold outline-none transition focus:border-slate-950"
                placeholder="Nhập tin nhắn..."
              />
              <button
                type="button"
                onClick={handleSend}
                disabled={!draft.trim() || resetting}
                className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-slate-950 text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-300"
                aria-label="Gửi tin nhắn"
              >
                <Send className="h-4 w-4" />
              </button>
            </div>
          </div>
        </section>
      )}

      <button
        type="button"
        onClick={() => {
          setOpen((current) => {
            const next = !current;
            if (next) setUnreadCount(0);
            return next;
          });
        }}
        className="relative flex h-14 w-14 items-center justify-center rounded-full bg-slate-950 text-white shadow-2xl transition hover:-translate-y-0.5 hover:bg-slate-800"
        aria-label="Mở khung chat"
      >
        <MessageCircle className="h-6 w-6" />
        {unreadCount > 0 && (
          <span className="absolute -right-1 -top-1 flex h-6 min-w-6 items-center justify-center rounded-full bg-red-600 px-1 text-xs font-black text-white">
            {Math.min(unreadCount, 9)}
          </span>
        )}
      </button>
    </div>
  );
};

export default CustomerChatWidget;
