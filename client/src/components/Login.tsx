import { useState } from 'react';
import { useAuth } from '../context/AuthContext';
import { authApi } from '../api/api';

const Login: React.FC = () => {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [pending, setPending] = useState(false);
  const [rejected, setRejected] = useState(false);
  const [rejectionReason, setRejectionReason] = useState('');
  const [loading, setLoading] = useState(false);
  const { login } = useAuth();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setPending(false);
    setRejected(false);
    setRejectionReason('');
    setLoading(true);
    
    try {
      const response = await authApi.login({ username, password });
      login(response);
    } catch (err: any) {
      const message = err.response?.data?.message;
      const reason = err.response?.data?.reason;
      
      if (message === 'pending') {
        setPending(true);
        setError(reason || 'Ваш аккаунт ожидает подтверждения администратора.');
      } else if (message === 'rejected') {
        setRejected(true);
        setRejectionReason(reason || 'Ваша регистрация была отклонена.');
      } else {
        setError(err.response?.data?.message || 'Ошибка входа');
      }
    } finally {
      setLoading(false);
    }
  };

  const handleLogout = () => {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    window.location.href = '/';
  };

  if (pending) {
    return (
      <div className="bg-white/10 backdrop-blur-md border border-white/20 rounded-2xl p-8 shadow-2xl text-center max-w-md">
        <div className="mb-6">
          <svg className="w-20 h-20 mx-auto text-yellow-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
          </svg>
        </div>
        <h2 className="text-2xl font-bold text-white mb-4">Ожидание подтверждения</h2>
        <p className="text-gray-300 mb-6">Ваш аккаунт ожидает подтверждения администратора. Пожалуйста, подождите.</p>
        <button
          onClick={handleLogout}
          className="bg-gray-600 hover:bg-gray-500 text-white font-bold py-2 px-6 rounded-lg transition-all"
        >
          Выйти
        </button>
      </div>
    );
  }

  if (rejected) {
    return (
      <div className="bg-white/10 backdrop-blur-md border border-white/20 rounded-2xl p-8 shadow-2xl text-center max-w-md">
        <div className="mb-6">
          <svg className="w-20 h-20 mx-auto text-red-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
          </svg>
        </div>
        <h2 className="text-2xl font-bold text-red-400 mb-4">Вам отказано в регистрации</h2>
        <p className="text-gray-300 mb-2">Причина:</p>
        <p className="text-white mb-6">{rejectionReason}</p>
        <p className="text-4xl mb-6">&#128546;</p>
        <button
          onClick={handleLogout}
          className="bg-gray-600 hover:bg-gray-500 text-white font-bold py-2 px-6 rounded-lg transition-all"
        >
          Выйти
        </button>
      </div>
    );
  }

  return (
    <div className="bg-white/10 backdrop-blur-md border border-white/20 rounded-2xl p-8 shadow-2xl">
      <h2 className="text-2xl font-bold text-white text-center mb-6">Вход в систему</h2>
      
      {error && (
        <div className="bg-red-500/20 border border-red-500/50 text-red-200 px-4 py-3 rounded-lg mb-4 animate-shake">
          {error}
        </div>
      )}
      
      <form onSubmit={handleSubmit}>
        <div className="mb-4">
          <label htmlFor="login-username" className="block text-gray-300 text-sm font-medium mb-2">Логин</label>
          <input
            id="login-username"
            type="text"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-purple-500 focus:border-transparent transition-all"
            placeholder="Ваш логин"
            required
          />
        </div>
        
        <div className="mb-6">
          <label htmlFor="login-password" className="block text-gray-300 text-sm font-medium mb-2">Пароль</label>
          <input
            id="login-password"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-purple-500 focus:border-transparent transition-all"
            placeholder="Ваш пароль"
            required
          />
        </div>
        
        <button
          type="submit"
          disabled={loading}
          className="w-full bg-gradient-to-r from-purple-600 to-indigo-600 text-white font-bold py-3 px-4 rounded-lg hover:from-purple-500 hover:to-indigo-500 disabled:opacity-50 disabled:cursor-not-allowed transition-all duration-300 transform hover:scale-[1.02]"
        >
          {loading ? (
            <span className="flex items-center justify-center gap-2">
              <svg className="animate-spin h-5 w-5" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" fill="none" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
              </svg>
              Вход...
            </span>
          ) : 'Войти'}
        </button>
      </form>
    </div>
  );
};

export default Login;
