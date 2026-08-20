import {
  BarChart3,
  Download,
  PackageCheck,
  ReceiptText,
  RefreshCw,
  ShoppingBag,
  TrendingUp,
  WalletCards,
} from 'lucide-react';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { exportRevenueReport, getDashboardReport } from '../../api/reportApi';
import { buildAssetUrl } from '../../api/request';
import Toast from '../../components/toast/Toast';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const currentDate = new Date();

const monthOptions = Array.from({ length: 12 }, (_, index) => index + 1);
const quarterOptions = Array.from({ length: 4 }, (_, index) => index + 1);
const yearOptions = Array.from({ length: 6 }, (_, index) => currentDate.getFullYear() - index);

const normalizeDashboard = (data = {}) => {
  const quarter = valueOf(data, 'quarter', 'Quarter');

  return {
    month: Number(valueOf(data, 'month', 'Month') || currentDate.getMonth() + 1),
    quarter: quarter == null ? null : Number(quarter),
    year: Number(valueOf(data, 'year', 'Year') || currentDate.getFullYear()),
    totalRevenue: Number(valueOf(data, 'totalRevenue', 'TotalRevenue') || 0),
    totalOrders: Number(valueOf(data, 'totalOrders', 'TotalOrders') || 0),
    successOrders: Number(valueOf(data, 'successOrders', 'SuccessOrders') || 0),
    pendingOrders: Number(valueOf(data, 'pendingOrders', 'PendingOrders') || 0),
    shippingOrders: Number(valueOf(data, 'shippingOrders', 'ShippingOrders') || 0),
    canceledOrders: Number(valueOf(data, 'canceledOrders', 'CanceledOrders') || 0),
    totalProductsSold: Number(valueOf(data, 'totalProductsSold', 'TotalProductsSold') || 0),
    averageOrderValue: Number(valueOf(data, 'averageOrderValue', 'AverageOrderValue') || 0),
    dailyRevenue: (valueOf(data, 'dailyRevenue', 'DailyRevenue') || []).map((item) => ({
      label: valueOf(item, 'label', 'Label') || '',
      date: valueOf(item, 'date', 'Date'),
      revenue: Number(valueOf(item, 'revenue', 'Revenue') || 0),
      orderCount: Number(valueOf(item, 'orderCount', 'OrderCount') || 0),
    })),
    statusCounts: (valueOf(data, 'statusCounts', 'StatusCounts') || []).map((item) => ({
      status: valueOf(item, 'status', 'Status') || '',
      label: valueOf(item, 'label', 'Label') || '',
      count: Number(valueOf(item, 'count', 'Count') || 0),
    })),
    topProducts: (valueOf(data, 'topProducts', 'TopProducts') || []).map((item) => ({
      productId: valueOf(item, 'productId', 'ProductId'),
      productName: valueOf(item, 'productName', 'ProductName') || 'Sản phẩm',
      brandName: valueOf(item, 'brandName', 'BrandName') || 'Thương hiệu',
      categoryName: valueOf(item, 'categoryName', 'CategoryName') || 'Loại giày',
      imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
      quantitySold: Number(valueOf(item, 'quantitySold', 'QuantitySold') || 0),
      revenue: Number(valueOf(item, 'revenue', 'Revenue') || 0),
    })),
    recentOrders: (valueOf(data, 'recentOrders', 'RecentOrders') || []).map((item) => ({
      orderId: valueOf(item, 'orderId', 'OrderId'),
      orderDate: valueOf(item, 'orderDate', 'OrderDate'),
      customerName: valueOf(item, 'customerName', 'CustomerName') || 'Khách lẻ',
      status: valueOf(item, 'status', 'Status') || '',
      statusLabel: valueOf(item, 'statusLabel', 'StatusLabel') || '',
      totalPrice: Number(valueOf(item, 'totalPrice', 'TotalPrice') || 0),
    })),
  };
};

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

const downloadBlob = (blob, fileName) => {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
};

const StatCard = ({ title, value, helper, Icon, accent = 'text-indigo-600', suffix }) => (
  <article className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
    <div className="flex items-start justify-between gap-4">
      <div>
        <p className="text-sm font-bold text-slate-500">{title}</p>
        <p className="mt-3 text-3xl font-black text-slate-950">
          {value}
          {suffix && <span className="ml-1 text-lg">{suffix}</span>}
        </p>
      </div>
      <span className={`flex h-11 w-11 items-center justify-center rounded-xl bg-slate-100 ${accent}`}>
        <Icon className="h-5 w-5" />
      </span>
    </div>
    {helper && <p className="mt-4 text-sm font-semibold text-slate-500">{helper}</p>}
  </article>
);

const DashboardPage = () => {
  const [filters, setFilters] = useState({
    periodType: 'month',
    month: currentDate.getMonth() + 1,
    quarter: Math.floor(currentDate.getMonth() / 3) + 1,
    year: currentDate.getFullYear(),
  });
  const [dashboard, setDashboard] = useState(() => normalizeDashboard());
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const reportFilters = useMemo(() => (
    filters.periodType === 'quarter'
      ? { quarter: filters.quarter, year: filters.year }
      : { month: filters.month, year: filters.year }
  ), [filters.month, filters.periodType, filters.quarter, filters.year]);

  const periodLabel = dashboard.quarter
    ? `Quý ${dashboard.quarter}/${dashboard.year}`
    : `Tháng ${dashboard.month}/${dashboard.year}`;
  const isQuarterView = Boolean(dashboard.quarter);

  const maxRevenue = useMemo(
    () => Math.max(...dashboard.dailyRevenue.map((item) => item.revenue), 1),
    [dashboard.dailyRevenue],
  );

  const maxStatusCount = useMemo(
    () => Math.max(...dashboard.statusCounts.map((item) => item.count), 1),
    [dashboard.statusCounts],
  );

  const loadDashboard = useCallback(async () => {
    setLoading(true);

    try {
      const data = await getDashboardReport(reportFilters);
      setDashboard(normalizeDashboard(data));
    } catch (error) {
      setToast({ message: error.message || 'Không tải được dữ liệu dashboard.', type: 'error' });
    } finally {
      setLoading(false);
    }
  }, [reportFilters]);

  useEffect(() => {
    const timerId = window.setTimeout(loadDashboard, 0);
    return () => window.clearTimeout(timerId);
  }, [loadDashboard]);

  const handleFilterChange = (field, value) => {
    setFilters((current) => ({
      ...current,
      [field]: field === 'periodType' ? value : Number(value),
    }));
  };

  const handleExport = async () => {
    setExporting(true);

    try {
      const { blob, fileName } = await exportRevenueReport(reportFilters);
      downloadBlob(blob, fileName);
      setToast({ message: 'Đã xuất báo cáo Excel.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message || 'Không xuất được báo cáo Excel.', type: 'error' });
    } finally {
      setExporting(false);
    }
  };

  return (
    <section className="space-y-6">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="flex flex-col justify-between gap-4 xl:flex-row xl:items-end">
        <div className="xl:w-[280px] xl:flex-none">
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Shoe Store</p>
          <h1 className="mt-1 text-4xl font-black text-slate-950">Dashboard</h1>
          <p className="mt-2 text-sm font-semibold text-slate-500">
            Theo dõi doanh thu, đơn hàng và sản phẩm bán chạy theo tháng hoặc quý.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3 xl:min-w-0 xl:flex-1 xl:flex-nowrap xl:justify-end">
          <div className="flex h-11 overflow-hidden rounded-lg border border-slate-300 bg-white p-1">
            {[
              { value: 'month', label: 'Theo tháng' },
              { value: 'quarter', label: 'Theo quý' },
            ].map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => handleFilterChange('periodType', option.value)}
                className={`rounded-md px-2.5 text-sm font-black transition ${
                  filters.periodType === option.value
                    ? 'bg-slate-950 text-white'
                    : 'text-slate-600 hover:bg-slate-100 hover:text-slate-950'
                }`}
              >
                {option.label}
              </button>
            ))}
          </div>
          {filters.periodType === 'quarter' ? (
            <select
              value={filters.quarter}
              onChange={(event) => handleFilterChange('quarter', event.target.value)}
              className="h-11 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold outline-none transition focus:border-slate-950"
            >
              {quarterOptions.map((quarter) => (
                <option key={quarter} value={quarter}>Quý {quarter}</option>
              ))}
            </select>
          ) : (
            <select
              value={filters.month}
              onChange={(event) => handleFilterChange('month', event.target.value)}
              className="h-11 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold outline-none transition focus:border-slate-950"
            >
              {monthOptions.map((month) => (
                <option key={month} value={month}>Tháng {month}</option>
              ))}
            </select>
          )}
          <select
            value={filters.year}
            onChange={(event) => handleFilterChange('year', event.target.value)}
            className="h-11 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold outline-none transition focus:border-slate-950"
          >
            {yearOptions.map((year) => (
              <option key={year} value={year}>{year}</option>
            ))}
          </select>
          <button
            type="button"
            onClick={loadDashboard}
            disabled={loading}
            className="inline-flex h-11 items-center gap-2 whitespace-nowrap rounded-lg border border-slate-300 bg-white px-3 text-sm font-black text-slate-700 transition hover:border-slate-950 hover:text-slate-950 disabled:cursor-not-allowed disabled:opacity-60"
          >
            <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
            Tải dữ liệu
          </button>
          <button
            type="button"
            onClick={handleExport}
            disabled={exporting}
            className="inline-flex h-11 items-center gap-2 whitespace-nowrap rounded-lg bg-slate-950 px-3 text-sm font-black text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-400"
          >
            <Download className="h-4 w-4" />
            Xuất Excel
          </button>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
        <StatCard
          title="Doanh thu hoàn thành"
          value={formatCurrency(dashboard.totalRevenue)}
          helper={periodLabel}
          Icon={WalletCards}
          accent="text-emerald-600"
        />
        <StatCard
          title="Tổng đơn hàng"
          value={dashboard.totalOrders}
          helper={`${dashboard.successOrders} đơn hoàn thành`}
          Icon={ReceiptText}
          accent="text-indigo-600"
        />
        <StatCard
          title="Sản phẩm đã bán"
          value={dashboard.totalProductsSold}
          helper="Tính trên đơn hoàn thành"
          Icon={PackageCheck}
          accent="text-sky-600"
        />
        <StatCard
          title="Giá trị đơn trung bình"
          value={formatCurrency(dashboard.averageOrderValue)}
          helper="Doanh thu / đơn hoàn thành"
          Icon={TrendingUp}
          accent="text-red-600"
        />
      </div>

      <div className="grid gap-5 xl:grid-cols-[minmax(0,1.7fr)_minmax(340px,1fr)]">
        <article className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <div className="mb-5 flex items-center justify-between gap-3">
            <div>
              <p className="text-sm font-bold uppercase tracking-wide text-slate-500">
                {isQuarterView ? 'Doanh thu theo tháng' : 'Doanh thu theo ngày'}
              </p>
              <h2 className="mt-1 text-2xl font-black text-slate-950">{periodLabel}</h2>
            </div>
            <BarChart3 className="h-6 w-6 text-slate-400" />
          </div>

          <div className="overflow-x-auto pb-2">
            <div className={`flex h-72 items-end gap-2 border-b border-slate-200 px-1 ${isQuarterView ? 'min-w-[420px]' : 'min-w-[760px]'}`}>
              {dashboard.dailyRevenue.map((item) => {
                const height = Math.max((item.revenue / maxRevenue) * 220, item.revenue > 0 ? 10 : 2);

                return (
                  <div key={item.label} className="flex flex-1 flex-col items-center justify-end gap-2">
                    <div className="group relative flex w-full justify-center">
                      <div
                        className="w-full rounded-t-lg bg-slate-950 transition group-hover:bg-indigo-600"
                        style={{ height: `${height}px` }}
                      />
                      <div className="pointer-events-none absolute bottom-full z-10 mb-2 hidden min-w-36 rounded-lg bg-slate-950 px-3 py-2 text-center text-xs font-bold text-white shadow-xl group-hover:block">
                        {formatCurrency(item.revenue)}
                        <br />
                        {item.orderCount} đơn
                      </div>
                    </div>
                    <span className="text-xs font-bold text-slate-500">{item.label}</span>
                  </div>
                );
              })}
            </div>
          </div>
        </article>

        <article className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <div className="mb-5">
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Trạng thái đơn hàng</p>
            <h2 className="mt-1 text-2xl font-black text-slate-950">Phân bổ trong kỳ</h2>
          </div>

          <div className="space-y-4">
            {dashboard.statusCounts.map((item) => {
              const width = Math.max((item.count / maxStatusCount) * 100, item.count > 0 ? 8 : 2);

              return (
                <div key={item.status}>
                  <div className="mb-1 flex items-center justify-between gap-3 text-sm font-bold">
                    <span className="text-slate-700">{item.label}</span>
                    <span className="text-slate-950">{item.count}</span>
                  </div>
                  <div className="h-3 overflow-hidden rounded-full bg-slate-100">
                    <div className="h-full rounded-full bg-indigo-600" style={{ width: `${width}%` }} />
                  </div>
                </div>
              );
            })}
          </div>
        </article>
      </div>

      <div className="grid gap-5 xl:grid-cols-[minmax(380px,0.9fr)_minmax(0,1.1fr)]">
        <article className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <div className="mb-4 flex items-center justify-between">
            <div>
              <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Sản phẩm</p>
              <h2 className="mt-1 text-2xl font-black text-slate-950">Bán chạy</h2>
            </div>
            <ShoppingBag className="h-6 w-6 text-slate-400" />
          </div>

          <div className="space-y-3">
            {dashboard.topProducts.length ? dashboard.topProducts.map((product, index) => (
              <div key={product.productId || `${product.productName}-${index}`} className="flex items-center gap-3 rounded-xl border border-slate-100 bg-slate-50 p-3">
                <div className="flex h-14 w-14 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-white">
                  {product.imageUrl ? (
                    <img src={product.imageUrl} alt={product.productName} className="h-full w-full object-cover" />
                  ) : (
                    <ShoppingBag className="h-6 w-6 text-slate-400" />
                  )}
                </div>
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-black text-slate-950">{product.productName}</p>
                  <p className="mt-1 truncate text-xs font-bold text-slate-500">
                    {product.brandName} · {product.categoryName}
                  </p>
                </div>
                <div className="text-right">
                  <p className="text-sm font-black text-indigo-600">{product.quantitySold} đôi</p>
                  <p className="mt-1 text-xs font-bold text-slate-500">{formatCurrency(product.revenue)}</p>
                </div>
              </div>
            )) : (
              <div className="rounded-xl bg-slate-50 p-6 text-center text-sm font-bold text-slate-500">
                Chưa có sản phẩm bán ra trong kỳ này.
              </div>
            )}
          </div>
        </article>

        <article className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="border-b border-slate-200 p-5">
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Đơn hàng</p>
            <h2 className="mt-1 text-2xl font-black text-slate-950">Gần đây</h2>
          </div>

          <div className="overflow-x-auto">
            <table className="min-w-full text-left">
              <thead className="bg-slate-100 text-xs font-black uppercase text-slate-600">
                <tr>
                  <th className="px-5 py-3">Đơn</th>
                  <th className="px-5 py-3">Khách hàng</th>
                  <th className="px-5 py-3">Ngày đặt</th>
                  <th className="px-5 py-3">Trạng thái</th>
                  <th className="px-5 py-3 text-right">Tổng tiền</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {dashboard.recentOrders.length ? dashboard.recentOrders.map((order) => (
                  <tr key={order.orderId} className="text-sm font-semibold text-slate-700">
                    <td className="px-5 py-4 font-black text-slate-950">#{order.orderId}</td>
                    <td className="px-5 py-4">{order.customerName}</td>
                    <td className="px-5 py-4 whitespace-nowrap">{formatDateTime(order.orderDate)}</td>
                    <td className="px-5 py-4">
                      <span className="whitespace-nowrap rounded-full bg-slate-100 px-3 py-1 text-xs font-black text-slate-700">
                        {order.statusLabel}
                      </span>
                    </td>
                    <td className="px-5 py-4 text-right font-black text-slate-950">{formatCurrency(order.totalPrice)}</td>
                  </tr>
                )) : (
                  <tr>
                    <td colSpan={5} className="px-5 py-8 text-center text-sm font-bold text-slate-500">
                      Chưa có đơn hàng trong kỳ này.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </article>
      </div>
    </section>
  );
};

export default DashboardPage;
