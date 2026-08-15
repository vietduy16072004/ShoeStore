import { BellRing, MessageSquareText, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { createChatHubConnection, startConnection } from '../../api/chatHub';

const playNotifySound = () => {
  try {
    const AudioContext = window.AudioContext || window.webkitAudioContext;
    if (!AudioContext) return;

    const audioContext = new AudioContext();
    const oscillator = audioContext.createOscillator();
    const gainNode = audioContext.createGain();

    oscillator.type = 'sine';
    oscillator.frequency.setValueAtTime(880, audioContext.currentTime);
    gainNode.gain.setValueAtTime(0.06, audioContext.currentTime);
    gainNode.gain.exponentialRampToValueAtTime(0.001, audioContext.currentTime + 0.35);

    oscillator.connect(gainNode);
    gainNode.connect(audioContext.destination);
    oscillator.start();
    oscillator.stop(audioContext.currentTime + 0.35);
  } catch {
    // Browser có thể chặn âm thanh nếu chưa có tương tác người dùng.
  }
};

const AdminChatNotifier = () => {
  const navigate = useNavigate();
  const [notification, setNotification] = useState(null);
  const connectionRef = useRef(null);

  useEffect(() => {
    let ignore = false;
    const connection = createChatHubConnection();
    connectionRef.current = connection;

    connection.on('NotifyAdmin', (message, sessionId) => {
      if (ignore) return;

      playNotifySound();
      setNotification({
        id: `${Date.now()}-${Math.random()}`,
        message: message || 'Có khách hàng cần hỗ trợ trực tiếp!',
        sessionId,
      });

      window.dispatchEvent(new CustomEvent('chat-admin-notify', { detail: { sessionId } }));
    });

    const connect = async () => {
      try {
        await startConnection(connection);
        await connection.invoke('JoinAdminGroup');
      } catch {
        // Nếu backend chat chưa bật, layout admin vẫn hoạt động bình thường.
      }
    };

    connect();

    return () => {
      ignore = true;
      connection.stop();
      connectionRef.current = null;
    };
  }, []);

  if (!notification) return null;

  return (
    <div className="fixed right-5 top-5 z-[80] w-[calc(100%-2.5rem)] max-w-sm rounded-2xl border border-amber-200 bg-amber-50 p-4 text-amber-950 shadow-2xl">
      <div className="flex items-start gap-3">
        <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-amber-100 text-amber-700">
          <BellRing className="h-5 w-5" />
        </span>
        <div className="min-w-0 flex-1">
          <p className="text-sm font-black">Yêu cầu hỗ trợ mới</p>
          <p className="mt-1 text-sm font-semibold leading-6">{notification.message}</p>
          <button
            type="button"
            onClick={() => {
              navigate(`/admin/chats?sessionId=${notification.sessionId}`);
              setNotification(null);
            }}
            className="mt-3 inline-flex h-9 items-center gap-2 rounded-lg bg-slate-950 px-3 text-sm font-black text-white transition hover:bg-slate-800"
          >
            <MessageSquareText className="h-4 w-4" />
            Mở phiên chat
          </button>
        </div>
        <button
          type="button"
          onClick={() => setNotification(null)}
          className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-amber-800 transition hover:bg-amber-100"
          aria-label="Đóng thông báo chat"
        >
          <X className="h-4 w-4" />
        </button>
      </div>
    </div>
  );
};

export default AdminChatNotifier;
