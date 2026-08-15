import AdminFormModal from '../../components/admin/AdminFormModal';
import { createBrand } from '../../api/brandApi';

const CreateBrandModal = ({ onClose, onSaved }) => (
  <AdminFormModal
    title="Thêm thương hiệu"
    label="Tên thương hiệu"
    submitText="Thêm thương hiệu"
    onClose={onClose}
    onSubmit={async (name) => {
      await createBrand(name);
      onSaved();
    }}
  />
);

export default CreateBrandModal;
