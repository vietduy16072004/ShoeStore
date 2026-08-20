import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import ProductCard from '../../../../components/catalog/ProductCard';

const product = {
  id: 3,
  name: 'Nike Air Force 1',
  brandName: 'Nike',
  categoryName: 'Sneaker',
  originalPrice: 2500000,
  finalPrice: 2250000,
  discountPercent: 10,
  imageUrl: '/shoe.jpg',
};

const renderCard = (props = {}) => render(
  <MemoryRouter initialEntries={['/']}>
    <Routes>
      <Route path="/" element={<ProductCard product={product} {...props} />} />
      <Route path="/products/:id" element={<div>Product detail page</div>} />
    </Routes>
  </MemoryRouter>,
);

describe('Catalog ProductCard interactions', () => {
  it('navigates to product detail when the card is selected', () => {
    renderCard();
    fireEvent.click(screen.getByRole('link'));
    expect(screen.getByText('Product detail page')).toBeInTheDocument();
  });

  it('runs Buy Now without also navigating to product detail', () => {
    const onBuyNow = vi.fn();
    renderCard({ onBuyNow });
    fireEvent.click(screen.getByRole('button', { name: /Mua ngay/i }));
    expect(onBuyNow).toHaveBeenCalledWith(product);
    expect(screen.queryByText('Product detail page')).not.toBeInTheDocument();
  });

  it('runs Add to Cart without also navigating to product detail', () => {
    const onAddToCart = vi.fn();
    renderCard({ onAddToCart });
    fireEvent.click(screen.getByRole('button', { name: /Thêm giỏ/i }));
    expect(onAddToCart).toHaveBeenCalledWith(product);
    expect(screen.queryByText('Product detail page')).not.toBeInTheDocument();
  });
});
