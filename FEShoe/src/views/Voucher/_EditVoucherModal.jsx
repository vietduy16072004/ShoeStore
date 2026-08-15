import { updateVoucher } from '../../api/voucherApi';
import VoucherFormModal from './VoucherFormModal';

const EditVoucherModal = ({ voucher, onClose, onSaved }) => (
  <VoucherFormModal
    title="Sửa voucher"
    submitText="Lưu thay đổi"
    initialVoucher={voucher}
    onClose={onClose}
    onSubmit={async (form) => {
      await updateVoucher(voucher.id, form);
      await onSaved('Đã cập nhật voucher.');
    }}
  />
);

export default EditVoucherModal;
