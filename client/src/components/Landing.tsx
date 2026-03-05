import { useState, useEffect } from 'react';
import { useAuth } from '../context/AuthContext';
import Login from './Login';
import Register from './Register';
import PendingRegistration from './PendingRegistration';
import RejectedRegistration from './RejectedRegistration';

const Landing: React.FC = () => {
  const [showAuth, setShowAuth] = useState<'login' | 'register' | null>(null);
  const { registrationStatus } = useAuth();

  useEffect(() => {
    if (registrationStatus === 'pending') {
      setShowAuth(null);
    }
    if (registrationStatus === 'rejected') {
      setShowAuth(null);
    }
  }, [registrationStatus]);

  if (registrationStatus === 'pending') {
    return <PendingRegistration />;
  }

  if (registrationStatus === 'rejected') {
    return <RejectedRegistration reason="" />;
  }

  return (
    <div className="min-h-screen bg-gradient-to-br from-slate-900 via-purple-900 to-slate-900">
      <div className="absolute inset-0 overflow-hidden">
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-purple-500/30 rounded-full blur-3xl animate-pulse"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-blue-500/30 rounded-full blur-3xl animate-pulse" style={{ animationDelay: '1s' }}></div>
        <div className="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 w-96 h-96 bg-indigo-500/20 rounded-full blur-3xl animate-pulse" style={{ animationDelay: '2s' }}></div>
      </div>

      <div className="relative z-10 min-h-screen flex flex-col items-center justify-center px-4">
        <div className="text-center mb-12 animate-fade-in">
          <div className="inline-flex items-center justify-center w-24 h-24 bg-gradient-to-r from-purple-500 to-indigo-500 rounded-3xl mb-6 shadow-2xl shadow-purple-500/50">
            <svg className="w-12 h-12 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
            </svg>
          </div>
          <h1 className="text-5xl md:text-6xl font-bold text-white mb-4 tracking-tight">
            Hot<span className="text-transparent bg-clip-text bg-gradient-to-r from-purple-400 to-indigo-400">Desk</span>
          </h1>
          <p className="text-xl text-gray-300 max-w-2xl mx-auto leading-relaxed">
            Современная система бронирования рабочих мест в коворкинге.
            Выбирайте удобное место, бронируйте и работайте в удовольствие!
          </p>
        </div>

        {!showAuth ? (
          <div className="flex flex-col sm:flex-row gap-4 animate-slide-up">
            <button
              onClick={() => setShowAuth('login')}
              className="group relative px-8 py-4 bg-gradient-to-r from-purple-600 to-indigo-600 text-white font-semibold rounded-xl shadow-lg shadow-purple-500/30 hover:shadow-purple-500/50 transition-all duration-300 hover:-translate-y-1"
            >
              <span className="flex items-center gap-2">
                <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M11 16l-4-4m0 0l4-4m-4 4h14m-5 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h7a3 3 0 013 3v1" />
                </svg>
                Войти
              </span>
            </button>
            <button
              onClick={() => setShowAuth('register')}
              className="group relative px-8 py-4 bg-white/10 backdrop-blur-sm text-white font-semibold rounded-xl border border-white/20 hover:bg-white/20 transition-all duration-300 hover:-translate-y-1"
            >
              <span className="flex items-center gap-2">
                <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" xmlns="http://www.w3.org/2000/svg">
				  <path 
					strokeLinecap="round" 
					strokeLinejoin="round" 
					strokeWidth={2} 
					d="M14 5l7 7m0 0l-7 7m7-7H3" 
				  />
				</svg>
                Регистрация
              </span>
            </button>
          </div>
        ) : (
          <div className="w-full max-w-md animate-scale-in">
            <button
              onClick={() => setShowAuth(null)}
              className="mb-4 flex items-center gap-2 text-gray-400 hover:text-white transition-colors"
            >
              <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 19l-7-7 7-7" />
              </svg>
              Назад
            </button>
            {showAuth === 'login' ? <Login /> : <Register />}
          </div>
        )}

        <div className="mt-16 grid grid-cols-1 md:grid-cols-3 gap-6 max-w-4xl">
          {[
            { icon: '🖥️', title: 'Умный выбор', desc: 'Фильтруйте столы по оборудованию' },
            { icon: '📅', title: 'Быстрое бронирование', desc: 'Бронируйте в один клик' },
            { icon: '👥', title: 'Управление', desc: 'Контролируйте свои бронирования' }
          ].map((item, idx) => (
            <div
              key={idx}
              className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-6 text-center hover:bg-white/10 transition-all duration-300 hover:-translate-y-1"
              style={{ animationDelay: `${idx * 0.1}s` }}
            >
              <div className="text-4xl mb-3">{item.icon}</div>
              <h3 className="text-white font-semibold mb-2">{item.title}</h3>
              <p className="text-gray-400 text-sm">{item.desc}</p>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};

export default Landing;
