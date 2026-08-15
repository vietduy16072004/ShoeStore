import AdminFormModal from '../../components/admin/AdminFormModal';
import { createSize } from '../../api/sizeApi';

const CreateSizeModal = ({ onClose, onSaved }) => (
  <AdminFormModal
    title="Thêm kích thước giày"
    label="Kích thước"
    submitText="Thêm kích thước"
    onClose={onClose}
    onSubmit={async (name) => {
      await createSize(name);
      onSaved();
    }}
  />
);

export default CreateSizeModal;
