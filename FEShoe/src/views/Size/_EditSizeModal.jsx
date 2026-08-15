import AdminFormModal from '../../components/admin/AdminFormModal';
import { updateSize } from '../../api/sizeApi';

const getId = (item) => item.size_Id || item.Size_Id;
const getName = (item) => item.size_Name || item.Size_Name;

const EditSizeModal = ({ item, onClose, onSaved }) => (
  <AdminFormModal
    title="Sửa kích thước giày"
    label="Kích thước"
    initialValue={getName(item)}
    submitText="Lưu thay đổi"
    onClose={onClose}
    onSubmit={async (name) => {
      await updateSize(getId(item), name);
      onSaved();
    }}
  />
);

export default EditSizeModal;
