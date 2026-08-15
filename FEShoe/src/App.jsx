import { BrowserRouter } from 'react-router-dom';
import CustomerChatWidget from './components/chat/CustomerChatWidget';
import { AppRoutes } from './routes/AppRoutes';

export default function App() {
  return (
    <BrowserRouter>
      <AppRoutes />
      <CustomerChatWidget />
    </BrowserRouter>
  );
}
