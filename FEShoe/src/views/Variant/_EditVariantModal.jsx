import AdminFormModal from '../../components/admin/AdminFormModal';
import { updateVariant } from '../../api/variantApi';

const getId = (item) => item.variants_Id || item.Variants_Id;
const getName = (item) => item.variants_Name || item.Variants_Name;

const EditVariantModal = ({ item, onClose, onSaved }) => (
  <AdminFormModal
    title="Sửa màu giày"
    label="Tên màu/biến thể"
    initialValue={getName(item)}
    submitText="Lưu thay đổi"
    onClose={onClose}
    onSubmit={async (name) => {
      await updateVariant(getId(item), name);
      onSaved();
    }}
  />
);

export default EditVariantModal;
