import { createVoucher } from '../../api/voucherApi';
import VoucherFormModal from './VoucherFormModal';

const CreateVoucherModal = ({ onClose, onSaved }) => (
  <VoucherFormModal
    title="Thêm voucher"
    submitText="Thêm voucher"
    onClose={onClose}
    onSubmit={async (form) => {
      await createVoucher(form);
      await onSaved('Đã tạo voucher mới.');
    }}
  />
);

export default CreateVoucherModal;
