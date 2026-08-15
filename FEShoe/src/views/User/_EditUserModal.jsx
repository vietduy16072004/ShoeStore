import { updateUser } from '../../api/userApi';
import UserFormModal from './UserFormModal';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeUser = (user) => ({
  id: valueOf(user, 'user_Id', 'User_Id'),
  username: valueOf(user, 'username', 'Username') || '',
  fullname: valueOf(user, 'fullname', 'Fullname') || '',
  email: valueOf(user, 'email', 'Email') || '',
  phone: valueOf(user, 'phone', 'Phone') || '',
  dateOfBirth: valueOf(user, 'dateOfBirth', 'DateOfBirth'),
  address: valueOf(user, 'address', 'Address') || '',
  roleId: valueOf(user, 'roleId', 'role_Id', 'Role_Id'),
  role: valueOf(user, 'role', 'Role') || '',
});

const EditUserModal = ({ user, onClose, onSaved }) => {
  const normalizedUser = normalizeUser(user);

  return (
    <UserFormModal
      title="Sửa người dùng"
      submitText="Lưu thay đổi"
      mode="edit"
      initialUser={normalizedUser}
      onClose={onClose}
      onSubmit={async (form) => {
        await updateUser(normalizedUser.id, form);
        onSaved();
      }}
    />
  );
};

export default EditUserModal;
