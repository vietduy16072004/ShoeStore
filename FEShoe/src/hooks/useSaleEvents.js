import { useEffect, useState } from 'react';
import { getActiveSaleEvents } from '../api/catalogApi';
import { normalizeSaleEvent } from '../utils/catalogMapper';

export const useSaleEvents = () => {
  const [saleEvents, setSaleEvents] = useState([]);

  useEffect(() => {
    let ignore = false;

    const loadSaleEvents = async () => {
      try {
        const data = await getActiveSaleEvents();

        if (!ignore) {
          setSaleEvents((data || []).map(normalizeSaleEvent));
        }
      } catch (fetchError) {
        console.error(fetchError);
      }
    };

    loadSaleEvents();

    return () => {
      ignore = true;
    };
  }, []);

  return saleEvents;
};
