import AdminDataPage from '../../components/admin/AdminDataPage';
import { deleteBrand, getBrands } from '../../api/brandApi';
import CreateBrandModal from './_CreateBrandModal';
import EditBrandModal from './_EditBrandModal';

const BrandPage = () => (
  <AdminDataPage
    title="Thương hiệu"
    subtitle="Quản trị danh mục"
    searchPlaceholder="Tìm thương hiệu"
    nameHeader="Tên thương hiệu"
    emptyText="Không có thương hiệu."
    loadItems={getBrands}
    deleteItem={deleteBrand}
    getId={(item) => item.brand_Id || item.Brand_Id}
    getName={(item) => item.brand_Name || item.Brand_Name}
    CreateModal={CreateBrandModal}
    EditModal={EditBrandModal}
  />
);

export default BrandPage;
