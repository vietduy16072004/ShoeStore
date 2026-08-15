import { useEffect, useMemo, useState } from 'react';
import { getCatalogProducts } from '../api/catalogApi';
import { normalizeProduct } from '../utils/catalogMapper';

export const PAGE_SIZE = 9;

const initialPagination = {
  currentPage: 1,
  totalPages: 1,
  totalItems: 0,
  pageSize: PAGE_SIZE,
};

export const useCatalogProducts = (filters) => {
  const [products, setProducts] = useState([]);
  const [pagination, setPagination] = useState(initialPagination);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const requestParams = useMemo(
    () => ({
      ...filters,
      pageSize: PAGE_SIZE,
    }),
    [filters],
  );

  useEffect(() => {
    let ignore = false;

    const loadProducts = async () => {
      setLoading(true);
      setError('');

      try {
        const data = await getCatalogProducts(requestParams);

        if (!ignore) {
          setProducts((data.items || []).map(normalizeProduct));
          setPagination({
            currentPage: Number(data.currentPage || filters.page),
            totalPages: Math.max(Number(data.totalPages || 1), 1),
            totalItems: Number(data.totalItems || 0),
            pageSize: Number(data.pageSize || PAGE_SIZE),
          });
        }
      } catch (fetchError) {
        console.error(fetchError);

        if (!ignore) {
          setProducts([]);
          setError('Khong ket noi duoc catalog. Vui long kiem tra backend.');
        }
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadProducts();

    return () => {
      ignore = true;
    };
  }, [filters.page, requestParams]);

  return {
    products,
    pagination,
    loading,
    error,
  };
};
