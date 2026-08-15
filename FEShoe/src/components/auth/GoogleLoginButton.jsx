import { useEffect, useRef, useState } from 'react';
import { getGoogleConfig } from '../../api/authApi';

const GOOGLE_SCRIPT_ID = 'google-identity-services';

const loadGoogleIdentityScript = () =>
  new Promise((resolve, reject) => {
    if (window.google?.accounts?.id) {
      resolve();
      return;
    }

    const existingScript = document.getElementById(GOOGLE_SCRIPT_ID);
    if (existingScript) {
      existingScript.addEventListener('load', resolve, { once: true });
      existingScript.addEventListener('error', reject, { once: true });
      return;
    }

    const script = document.createElement('script');
    script.id = GOOGLE_SCRIPT_ID;
    script.src = 'https://accounts.google.com/gsi/client';
    script.async = true;
    script.defer = true;
    script.onload = resolve;
    script.onerror = reject;
    document.head.appendChild(script);
  });

const GoogleLoginButton = ({ disabled, onCredential, onError }) => {
  const buttonRef = useRef(null);
  const callbackRef = useRef(onCredential);
  const [ready, setReady] = useState(false);

  useEffect(() => {
    callbackRef.current = onCredential;
  }, [onCredential]);

  useEffect(() => {
    let cancelled = false;

    const initializeGoogleLogin = async () => {
      try {
        const [config] = await Promise.all([getGoogleConfig(), loadGoogleIdentityScript()]);
        if (cancelled || !buttonRef.current) return;

        const clientId = config.clientId || config.ClientId;
        if (!clientId) throw new Error('Không tìm thấy Google Client ID.');

        window.google.accounts.id.initialize({
          client_id: clientId,
          callback: ({ credential }) => {
            if (credential) callbackRef.current?.(credential);
          },
        });

        buttonRef.current.innerHTML = '';
        window.google.accounts.id.renderButton(buttonRef.current, {
          type: 'standard',
          theme: 'outline',
          size: 'large',
          text: 'signin_with',
          shape: 'rectangular',
          width: Math.min(buttonRef.current.clientWidth || 360, 400),
          locale: 'vi',
        });
        setReady(true);
      } catch (error) {
        if (!cancelled) onError?.(error);
      }
    };

    initializeGoogleLogin();

    return () => {
      cancelled = true;
    };
  }, [onError]);

  return (
    <div className={`relative min-h-11 w-full ${disabled ? 'pointer-events-none opacity-60' : ''}`}>
      <div ref={buttonRef} className="flex min-h-11 w-full justify-center" />
      {!ready && <div className="absolute inset-0 animate-pulse rounded-lg border border-slate-200 bg-slate-100" />}
    </div>
  );
};

export default GoogleLoginButton;
