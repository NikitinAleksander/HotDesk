import { useAuth } from '../context/AuthContext';

interface RejectedRegistrationProps {
  reason: string;
}

const RejectedRegistration: React.FC<RejectedRegistrationProps> = ({ reason }) => {
  const { logout } = useAuth();

  return (
    <div className="min-h-screen bg-gradient-to-br from-slate-900 via-purple-900 to-slate-900 flex items-center justify-center px-4">
      <div className="absolute inset-0 overflow-hidden">
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-red-500/30 rounded-full blur-3xl animate-pulse"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-pink-500/30 rounded-full blur-3xl animate-pulse" style={{ animationDelay: '1s' }}></div>
      </div>

      <div className="relative z-10 text-center max-w-md w-full">
        <div className="mb-8 animate-fade-in">
          <div className="inline-flex items-center justify-center w-32 h-32 bg-gradient-to-r from-red-500 to-pink-500 rounded-full mb-6 shadow-2xl shadow-red-500/50">
            <svg className="w-16 h-16 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            </svg>
          </div>
          <h1 className="text-4xl md:text-5xl font-bold text-white mb-4 tracking-tight">
            К сожалению...
          </h1>
          <p className="text-xl text-gray-300 mb-6">
            Вам отказали в регистрации
          </p>
          {reason && (
            <div className="bg-white/5 backdrop-blur-sm border border-red-500/50 rounded-xl p-6 mb-6">
              <p className="text-gray-300 leading-relaxed">
                <strong className="text-red-300 block mb-2">Причина:</strong>
                {reason}
              </p>
            </div>
          )}
        </div>

        <button
          onClick={logout}
          className="w-full px-8 py-4 bg-gradient-to-r from-red-600 to-pink-600 text-white font-semibold rounded-xl shadow-lg shadow-red-500/30 hover:shadow-red-500/50 transition-all duration-300 hover:-translate-y-1"
        >
          Выйти
        </button>
      </div>
    </div>
  );
};

export default RejectedRegistration;
