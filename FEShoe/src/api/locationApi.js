import { requestJson } from './request';

export const getProvinces = () => requestJson('/Location/provinces');

export const getDistricts = (provinceId) => requestJson(`/Location/districts/${provinceId}`);

export const getWards = (districtId) => requestJson(`/Location/wards/${districtId}`);

export const calculateShippingFee = ({ districtId, wardCode, weightInGram = 500 }) => {
  const params = new URLSearchParams({
    districtId: String(districtId),
    wardCode: String(wardCode),
    weightInGram: String(weightInGram),
  });

  return requestJson(`/Location/fee?${params.toString()}`);
};
