import AdminFormModal from '../../components/admin/AdminFormModal';
import { createCategory } from '../../api/categoryApi';

const CreateCategoryModal = ({ onClose, onSaved }) => (
  <AdminFormModal
    title="Thêm loại giày"
    label="Tên loại giày"
    submitText="Thêm loại giày"
    onClose={onClose}
    onSubmit={async (name) => {
      await createCategory(name);
      onSaved();
    }}
  />
);

export default CreateCategoryModal;
