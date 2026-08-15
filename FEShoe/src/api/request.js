import { API_BASE_URL } from './apiConfig';
import { getAuthUser } from '../utils/authStorage';

export const API_ORIGIN = API_BASE_URL.replace(/\/api\/?$/i, '');

export const buildAssetUrl = (url) => {
  if (!url) return '';
  if (/^https?:\/\//i.test(url)) return url;
  return `${API_ORIGIN}${url.startsWith('/') ? url : `/${url}`}`;
};

const collectMessages = (value) => {
  if (!value) return [];
  if (typeof value === 'string') return [value];
  if (Array.isArray(value)) return value.flatMap(collectMessages);
  if (typeof value === 'object') {
    if (value.errorMessage) return [value.errorMessage];
    if (value.errors) return collectMessages(value.errors);
    return Object.entries(value)
      .filter(([key]) => !['rawValue', 'attemptedValue', 'validationState'].includes(key))
      .flatMap(([, item]) => collectMessages(item));
  }
  return [];
};

const buildErrorMessage = (result) => {
  const messages = [
    result?.message,
    ...collectMessages(result?.errors),
  ].filter(Boolean);

  const fallbackMessages = messages.length ? messages : collectMessages(result);

  return [...new Set(fallbackMessages)].join('\n') || 'Không thể xử lý yêu cầu.';
};

export const requestJson = async (path, options = {}) => {
  const authUser = getAuthUser();
  const headers = new Headers(options.headers || {});

  if (authUser?.token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${authUser.token}`);
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers,
  });

  const text = await response.text();
  let result = {};

  if (text) {
    try {
      result = JSON.parse(text);
    } catch {
      const cleanText = text.replace(/<[^>]*>/g, ' ').replace(/\s+/g, ' ').trim();
      const shortText = cleanText.length > 240 ? `${cleanText.slice(0, 240)}...` : cleanText;
      throw new Error(shortText || 'Backend trả về dữ liệu không hợp lệ.');
    }
  }

  if (!response.ok || result.success === false) {
    throw new Error(buildErrorMessage(result));
  }

  return result.data ?? result;
};

export const requestForm = (path, formData, options = {}) =>
  requestJson(path, {
    ...options,
    body: formData,
  });
