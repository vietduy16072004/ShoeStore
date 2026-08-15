import AdminDataPage from '../../components/admin/AdminDataPage';
import { deleteVariant, getVariants } from '../../api/variantApi';
import CreateVariantModal from './_CreateVariantModal';
import EditVariantModal from './_EditVariantModal';

const VariantPage = () => (
  <AdminDataPage
    title="Màu giày"
    subtitle="Quản trị thuộc tính"
    searchPlaceholder="Tìm màu giày"
    nameHeader="Tên màu/biến thể"
    emptyText="Không có màu giày."
    loadItems={getVariants}
    deleteItem={deleteVariant}
    getId={(item) => item.variants_Id || item.Variants_Id}
    getName={(item) => item.variants_Name || item.Variants_Name}
    showProductCount={false}
    CreateModal={CreateVariantModal}
    EditModal={EditVariantModal}
  />
);

export default VariantPage;
