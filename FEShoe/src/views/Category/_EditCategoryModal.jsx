import AdminFormModal from '../../components/admin/AdminFormModal';
import { updateCategory } from '../../api/categoryApi';

const getId = (item) => item.category_Id || item.Category_Id;
const getName = (item) => item.category_Name || item.Category_Name;

const EditCategoryModal = ({ item, onClose, onSaved }) => (
  <AdminFormModal
    title="Sửa loại giày"
    label="Tên loại giày"
    initialValue={getName(item)}
    submitText="Lưu thay đổi"
    onClose={onClose}
    onSubmit={async (name) => {
      await updateCategory(getId(item), name);
      onSaved();
    }}
  />
);

export default EditCategoryModal;
