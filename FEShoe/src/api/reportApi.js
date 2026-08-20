import { API_BASE_URL } from './apiConfig';
import { requestJson } from './request';
import { getAuthUser } from '../utils/authStorage';

const buildQuery = (params = {}) => {
  const query = new URLSearchParams();

  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      query.set(key, value);
    }
  });

  return query.toString();
};

export const getDashboardReport = (params) => {
  const query = buildQuery(params);
  return requestJson(`/admin/Report/dashboard${query ? `?${query}` : ''}`);
};

export const exportRevenueReport = async (params) => {
  const query = buildQuery(params);
  const authUser = getAuthUser();
  const headers = new Headers();

  if (authUser?.token) {
    headers.set('Authorization', `Bearer ${authUser.token}`);
  }

  const response = await fetch(`${API_BASE_URL}/admin/Report/export-revenue${query ? `?${query}` : ''}`, {
    headers,
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || 'Không thể xuất báo cáo Excel.');
  }

  const blob = await response.blob();
  const disposition = response.headers.get('Content-Disposition') || '';
  const utf8FileName = disposition.match(/filename\*=UTF-8''([^;]+)/i)?.[1];
  const asciiFileName = disposition.match(/filename="?([^"]+)"?/i)?.[1];
  const fileName = utf8FileName
    ? decodeURIComponent(utf8FileName)
    : asciiFileName || `BaoCaoDoanhThu_${params?.quarter ? `Q${params.quarter}` : `T${params?.month || ''}`}_${params?.year || ''}.xlsx`;

  return { blob, fileName };
};
