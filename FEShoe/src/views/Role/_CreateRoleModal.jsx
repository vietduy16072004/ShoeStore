import { createRole } from '../../api/roleApi';
import RoleFormModal from './RoleFormModal';

const CreateRoleModal = ({ onClose, onSaved }) => (
  <RoleFormModal
    title="Thêm vai trò"
    submitText="Thêm vai trò"
    onClose={onClose}
    onSubmit={async (form) => {
      await createRole(form);
      await onSaved('Đã tạo vai trò mới.');
    }}
  />
);

export default CreateRoleModal;
