import { createDiscountEvent } from '../../api/discountEventApi';
import DiscountEventFormModal from './DiscountEventFormModal';

const CreateDiscountEventModal = ({ onClose, onSaved }) => (
  <DiscountEventFormModal
    title="Thêm chương trình"
    submitText="Thêm chương trình"
    onClose={onClose}
    onSubmit={async (form) => {
      await createDiscountEvent(form);
      onSaved();
    }}
  />
);

export default CreateDiscountEventModal;
