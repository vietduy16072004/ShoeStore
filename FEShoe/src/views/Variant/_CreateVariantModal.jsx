import AdminFormModal from '../../components/admin/AdminFormModal';
import { createVariant } from '../../api/variantApi';

const CreateVariantModal = ({ onClose, onSaved }) => (
  <AdminFormModal
    title="Thêm màu giày"
    label="Tên màu/biến thể"
    submitText="Thêm màu"
    onClose={onClose}
    onSubmit={async (name) => {
      await createVariant(name);
      onSaved();
    }}
  />
);

export default CreateVariantModal;
