import { AuthProvider, useAuth } from './context/AuthContext';
import Landing from './components/Landing';
import Dashboard from './components/Dashboard';

const AppContent: React.FC = () => {
  const { isAuthenticated, registrationStatus } = useAuth();
  
  // Если пользователь не авторизован или имеет статус pending/rejected, показываем Landing
  if (!isAuthenticated || registrationStatus) {
    return <Landing />;
  }
  
  return <Dashboard />;
};

const App: React.FC = () => {
  return (
    <AuthProvider>
      <AppContent />
    </AuthProvider>
  );
};

export default App;
