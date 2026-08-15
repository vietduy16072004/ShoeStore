import AdminFormModal from '../../components/admin/AdminFormModal';
import { updateBrand } from '../../api/brandApi';

const getId = (item) => item.brand_Id || item.Brand_Id;
const getName = (item) => item.brand_Name || item.Brand_Name;

const EditBrandModal = ({ item, onClose, onSaved }) => (
  <AdminFormModal
    title="Sửa thương hiệu"
    label="Tên thương hiệu"
    initialValue={getName(item)}
    submitText="Lưu thay đổi"
    onClose={onClose}
    onSubmit={async (name) => {
      await updateBrand(getId(item), name);
      onSaved();
    }}
  />
);

export default EditBrandModal;
