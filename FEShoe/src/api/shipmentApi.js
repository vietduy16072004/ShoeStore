import { requestJson } from './request';

export const getAdminShipments = () => requestJson('/Shipment/admin');

export const getShipmentTracking = (shipmentId) => requestJson(`/Shipment/tracking/${shipmentId}`);

export const getUserShipmentTracking = (shipmentId) => requestJson(`/Shipment/tracking/${shipmentId}/mine`);
