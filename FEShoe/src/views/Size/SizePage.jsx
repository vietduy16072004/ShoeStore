import AdminDataPage from '../../components/admin/AdminDataPage';
import { deleteSize, getSizes } from '../../api/sizeApi';
import CreateSizeModal from './_CreateSizeModal';
import EditSizeModal from './_EditSizeModal';

const SizePage = () => (
  <AdminDataPage
    title="Kích thước giày"
    subtitle="Quản trị thuộc tính"
    searchPlaceholder="Tìm kích thước"
    nameHeader="Kích thước"
    emptyText="Không có kích thước."
    loadItems={getSizes}
    deleteItem={deleteSize}
    getId={(item) => item.size_Id || item.Size_Id}
    getName={(item) => item.size_Name || item.Size_Name}
    showProductCount={false}
    CreateModal={CreateSizeModal}
    EditModal={EditSizeModal}
  />
);

export default SizePage;
