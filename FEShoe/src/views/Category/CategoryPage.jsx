import AdminDataPage from '../../components/admin/AdminDataPage';
import { deleteCategory, getCategories } from '../../api/categoryApi';
import CreateCategoryModal from './_CreateCategoryModal';
import EditCategoryModal from './_EditCategoryModal';

const CategoryPage = () => (
  <AdminDataPage
    title="Loại giày"
    subtitle="Quản trị danh mục"
    searchPlaceholder="Tìm loại giày"
    nameHeader="Tên loại giày"
    emptyText="Không có loại giày."
    loadItems={getCategories}
    deleteItem={deleteCategory}
    getId={(item) => item.category_Id || item.Category_Id}
    getName={(item) => item.category_Name || item.Category_Name}
    CreateModal={CreateCategoryModal}
    EditModal={EditCategoryModal}
  />
);

export default CategoryPage;
