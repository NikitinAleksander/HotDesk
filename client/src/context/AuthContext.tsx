import React, { createContext, useContext, useState, useEffect, type ReactNode } from 'react';
import type { LoginResponse } from '../api/api';

interface AuthContextType {
  user: LoginResponse | null;
  login: (userData: LoginResponse, status?: 'pending' | 'rejected' | null) => void;
  logout: () => void;
  isAuthenticated: boolean;
  isAdmin: boolean;
  registrationStatus: 'pending' | 'rejected' | null;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<LoginResponse | null>(null);
  const [registrationStatus, setRegistrationStatus] = useState<'pending' | 'rejected' | null>(null);

  useEffect(() => {
    const token = localStorage.getItem('token');
    const username = localStorage.getItem('username');
    const role = localStorage.getItem('role');
    const fullName = localStorage.getItem('fullName');
    const registrationStatus = localStorage.getItem('registrationStatus') as 'pending' | 'rejected' | null;

    if (token && username && role) {
      setUser({ token, username, role, fullName: fullName || '' });
    }
    if (registrationStatus) {
      setRegistrationStatus(registrationStatus);
    }
  }, []);

  const login = (userData: LoginResponse, status: 'pending' | 'rejected' | null = null) => {
    localStorage.setItem('token', userData.token);
    localStorage.setItem('username', userData.username);
    localStorage.setItem('role', userData.role);
    localStorage.setItem('fullName', userData.fullName);
    if (status) {
      localStorage.setItem('registrationStatus', status);
    } else {
      localStorage.removeItem('registrationStatus');
    }
    setUser(userData);
    if (status) {
      setRegistrationStatus(status);
    } else {
      setRegistrationStatus(null);
    }
  };

  const logout = () => {
    localStorage.removeItem('token');
    localStorage.removeItem('username');
    localStorage.removeItem('role');
    localStorage.removeItem('fullName');
    localStorage.removeItem('registrationStatus');
    setUser(null);
    setRegistrationStatus(null);
  };

  return (
    <AuthContext.Provider value={{
      user,
      login,
      logout,
      isAuthenticated: !!user,
      isAdmin: user?.role === 'Admin',
      registrationStatus
    }}>
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
