import { createUser } from '../../api/userApi';
import UserFormModal from './UserFormModal';

const CreateUserModal = ({ onClose, onSaved }) => (
  <UserFormModal
    title="Thêm người dùng"
    submitText="Thêm người dùng"
    mode="create"
    onClose={onClose}
    onSubmit={async (form) => {
      await createUser(form);
      onSaved();
    }}
  />
);

export default CreateUserModal;
