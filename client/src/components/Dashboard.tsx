import React, { useState, useEffect } from 'react';
import { useAuth } from '../context/AuthContext';
import { 
  buildingsApi, roomsApi, equipmentApi, desksApi, usersApi, bookingsApi,
  type Building, type Room, type Equipment, type Desk, type DeskFilter, type User, type Booking 
} from '../api/api';
import DeskCard from './DeskCard';

type View = 'buildings' | 'rooms' | 'desks' | 'myBookings' | 'users';

const Dashboard: React.FC = () => {
  const { user, logout, isAdmin } = useAuth();
  const [view, setView] = useState<View>('buildings');
  const [prevView, setPrevView] = useState<View>('buildings');
  const [buildings, setBuildings] = useState<Building[]>([]);
  const [rooms, setRooms] = useState<Room[]>([]);
  const [equipment, setEquipment] = useState<Equipment[]>([]);
  const [desks, setDesks] = useState<Desk[]>([]);
  const [users, setUsers] = useState<User[]>([]);
  const [myBookings, setMyBookings] = useState<Booking[]>([]);
  const [allBookings, setAllBookings] = useState<Booking[]>([]);
  const [expandedUser, setExpandedUser] = useState<number | null>(null);
  
  const [selectedBuilding, setSelectedBuilding] = useState<Building | null>(null);
  const [selectedRoom, setSelectedRoom] = useState<Room | null>(null);
  
  const [showCreateBuilding, setShowCreateBuilding] = useState(false);
  const [showCreateRoom, setShowCreateRoom] = useState(false);
  const [showCreateDesk, setShowCreateDesk] = useState(false);
  const [showCreateEquipment, setShowCreateEquipment] = useState(false);
  
  const [selectedDate, setSelectedDate] = useState(new Date().toISOString().split('T')[0]);
  
  const [filters, setFilters] = useState<DeskFilter>({
    hasMonitor: undefined,
    hasHeadphones: undefined,
    hasStandingDesk: undefined,
    monitorSize: undefined,
  });

  const [newBuilding, setNewBuilding] = useState({ name: '', address: '', photoUrl: '', workStart: '08:00', workEnd: '20:00' });
  const [newRoom, setNewRoom] = useState({ buildingId: 0, name: '', description: '', photoUrl: '' });
  const [newDesk, setNewDesk] = useState({ roomId: 0, number: 0, hasMonitor: true, monitorSize: '24', monitorCount: 1, hasHeadphones: false, hasStandingDesk: false, notes: '' });
  const [newEquipment, setNewEquipment] = useState({ buildingId: 0, name: '', type: 'Other', totalQuantity: 1 });
  
  const [showCreateBooking, setShowCreateBooking] = useState(false);
  const [newBooking, setNewBooking] = useState({
    userId: 0,
    deskId: 0,
    bookingDate: new Date().toISOString().split('T')[0],
    startTime: '09:00',
    endTime: '17:00',
    isAllDay: false,
    equipment: [] as { equipmentId: number; quantity: number }[]
  });

  const [editingDesk, setEditingDesk] = useState<Desk | null>(null);
  const [modalRooms, setModalRooms] = useState<Room[]>([]);
  const [modalDesks, setModalDesks] = useState<Desk[]>([]);
  const [modalSelectedBuilding, setModalSelectedBuilding] = useState<Building | null>(null);
  const [modalSelectedRoom, setModalSelectedRoom] = useState<Room | null>(null);
  const [modalEquipment, setModalEquipment] = useState<Equipment[]>([]);
  const [selectedModalEquipment, setSelectedModalEquipment] = useState<{ equipmentId: number; quantity: number }[]>([]);

  const goToView = (newView: View) => {
    setPrevView(view);
    setView(newView);
  };

  const goBack = () => {
    if (view === 'desks' && selectedRoom) {
      setSelectedRoom(null);
      setView('rooms');
    } else if (view === 'rooms' && selectedBuilding) {
      setSelectedBuilding(null);
      setView('buildings');
    } else if (view === 'myBookings' || view === 'users') {
      goToView('buildings');
      setSelectedBuilding(null);
      setSelectedRoom(null);
    } else {
      setView(prevView);
    }
  };

  const goHome = () => {
    setView('buildings');
    setPrevView('buildings');
    setSelectedBuilding(null);
    setSelectedRoom(null);
  };

  const loadBuildings = async () => {
    try {
      const data = await buildingsApi.getAll();
      setBuildings(data);
    } catch (err) {
      console.error('Failed to load buildings:', err);
    }
  };

  const loadRooms = async (buildingId: number) => {
    try {
      const data = await roomsApi.getByBuilding(buildingId);
      setRooms(data);
    } catch (err) {
      console.error('Failed to load rooms:', err);
    }
  };

  const loadDesks = async () => {
    if (!selectedRoom) return;
    try {
      const data = await desksApi.getAll({ roomId: selectedRoom.id, date: selectedDate, ...filters });
      setDesks(data);
    } catch (err) {
      console.error('Failed to load desks:', err);
    }
  };

  const handleBuildingClick = async (building: Building) => {
    setSelectedBuilding(building);
    loadRooms(building.id);
    try {
      const data = await equipmentApi.getByBuilding(building.id);
      setEquipment(data);
    } catch (err) {
      console.error('Failed to load equipment:', err);
    }
    setView('rooms');
  };

  const handleRoomClick = (room: Room) => {
    setSelectedRoom(room);
    setView('desks');
  };

  const handleCreateBuilding = async () => {
    try {
      await buildingsApi.create(newBuilding);
      setShowCreateBuilding(false);
      setNewBuilding({ name: '', address: '', photoUrl: '', workStart: '08:00', workEnd: '20:00' });
      loadBuildings();
    } catch (err) {
      console.error('Failed to create building:', err);
    }
  };

  const handleCreateRoom = async () => {
    try {
      await roomsApi.create({ ...newRoom, buildingId: selectedBuilding?.id || 0 });
      setShowCreateRoom(false);
      setNewRoom({ buildingId: 0, name: '', description: '', photoUrl: '' });
      if (selectedBuilding) loadRooms(selectedBuilding.id);
    } catch (err) {
      console.error('Failed to create room:', err);
    }
  };

  const handleCreateDesk = async () => {
    try {
      await desksApi.create({ ...newDesk, roomId: selectedRoom?.id || 0 });
      setShowCreateDesk(false);
      setNewDesk({ roomId: 0, number: 0, hasMonitor: true, monitorSize: '24', monitorCount: 1, hasHeadphones: false, hasStandingDesk: false, notes: '' });
      loadDesks();
    } catch (err) {
      console.error('Failed to create desk:', err);
    }
  };

  const handleCreateEquipment = async () => {
    try {
      await equipmentApi.create({ ...newEquipment, buildingId: selectedBuilding?.id || 0 });
      setShowCreateEquipment(false);
      setNewEquipment({ buildingId: 0, name: '', type: 'Other', totalQuantity: 1 });
      if (selectedBuilding) {
        const data = await equipmentApi.getByBuilding(selectedBuilding.id);
        setEquipment(data);
      }
    } catch (err) {
      console.error('Failed to create equipment:', err);
    }
  };

  const handleCreateBookingForUser = async () => {
    try {
      if (!newBooking.userId || !newBooking.deskId || !newBooking.bookingDate) {
        alert('Заполните все обязательные поля');
        return;
      }

      const bookingData = {
        userId: newBooking.userId,
        deskId: newBooking.deskId,
        bookingDate: newBooking.bookingDate,
        startTime: newBooking.isAllDay ? '00:00' : newBooking.startTime,
        endTime: newBooking.isAllDay ? '23:59' : newBooking.endTime,
        isAllDay: newBooking.isAllDay,
        equipment: selectedModalEquipment
      };

      await desksApi.adminBook(bookingData);
      setShowCreateBooking(false);
      setNewBooking({
        userId: 0,
        deskId: 0,
        bookingDate: new Date().toISOString().split('T')[0],
        startTime: '09:00',
        endTime: '17:00',
        isAllDay: false,
        equipment: []
      });
      setSelectedModalEquipment([]);
      loadAllBookings();
      alert('Бронирование успешно создано');
    } catch (err: any) {
      console.error('Failed to create booking:', err);
      alert(err.response?.data?.message || 'Ошибка при создании бронирования');
    }
  };

  const handleEditDesk = (desk: Desk) => {
    setEditingDesk(desk);
    setNewDesk({
      roomId: desk.roomId,
      number: desk.number,
      hasMonitor: desk.hasMonitor,
      monitorSize: desk.monitorSize,
      monitorCount: desk.monitorCount,
      hasHeadphones: desk.hasHeadphones,
      hasStandingDesk: desk.hasStandingDesk,
      notes: desk.notes || ''
    });
  };

  const handleCancelEdit = () => {
    setEditingDesk(null);
    setNewDesk({ roomId: 0, number: 0, hasMonitor: true, monitorSize: '24', monitorCount: 1, hasHeadphones: false, hasStandingDesk: false, notes: '' });
  };

  const handleUpdateDesk = async () => {
    if (!editingDesk) return;
    
    try {
      await desksApi.update(editingDesk.id, newDesk);
      setEditingDesk(null);
      setNewDesk({ roomId: 0, number: 0, hasMonitor: true, monitorSize: '24', monitorCount: 1, hasHeadphones: false, hasStandingDesk: false, notes: '' });
      loadDesks();
    } catch (err) {
      console.error('Failed to update desk:', err);
      alert('Ошибка при обновлении стола');
    }
  };

  const handleEditEquipment = async (eq: Equipment) => {
    const newName = prompt('Новое название:', eq.name);
    if (!newName) return;

    const newQuantity = prompt('Новое количество:', String(eq.totalQuantity));
    if (!newQuantity) return;

    try {
      await equipmentApi.update(eq.id, { 
        name: newName, 
        totalQuantity: parseInt(newQuantity),
        type: eq.type,
        buildingId: eq.buildingId 
      });
      const data = await equipmentApi.getByBuilding(selectedBuilding?.id || 0);
      setEquipment(data);
    } catch (err) {
      console.error('Failed to update equipment:', err);
    }
  };

  const handleDeleteEquipment = async (id: number) => {
    if (!confirm('Удалить оборудование?')) return;
    try {
      await equipmentApi.delete(id);
      const data = await equipmentApi.getByBuilding(selectedBuilding?.id || 0);
      setEquipment(data);
    } catch (err) {
      console.error('Failed to delete equipment:', err);
    }
  };

  useEffect(() => {
    loadBuildings();
    if (isAdmin) {
      loadUsers();
    }
  }, []);

  useEffect(() => {
    if (view === 'desks' && selectedRoom) {
      loadDesks();
    }
  }, [view, selectedRoom, selectedDate, filters]);

  const loadUsers = async () => {
    try {
      const data = await usersApi.getAll();
      setUsers(data);
    } catch (err) {
      console.error('Failed to load users:', err);
    }
  };

  useEffect(() => {
    if (view === 'users') loadUsers();
  }, [view]);

  const loadMyBookings = async () => {
    try {
      const data = await bookingsApi.getMy();
      setMyBookings(data);
    } catch (err) {
      console.error('Failed to load bookings:', err);
    }
  };

  const loadAllBookings = async () => {
    try {
      const data = await bookingsApi.getAll();
      setAllBookings(data);
    } catch (err) {
      console.error('Failed to load all bookings:', err);
    }
  };

  const handleCancelBooking = async (bookingId: number) => {
    if (!confirm('Вы уверены, что хотите отменить бронирование?')) return;
    try {
      await bookingsApi.cancel(bookingId);
      if (isAdmin) {
        loadAllBookings();
      } else {
        loadMyBookings();
      }
    } catch (err) {
      console.error('Failed to cancel booking:', err);
    }
  };

  const handleAdminCancelBooking = async (bookingId: number, userName: string) => {
    if (!confirm(`Отменить бронирование пользователя ${userName}?`)) return;
    try {
      await desksApi.adminCancelBooking(bookingId);
      loadAllBookings();
    } catch (err) {
      console.error('Failed to cancel booking:', err);
    }
  };

  const handleUserAction = async (userId: number, action: string, reason?: string) => {
    if (action !== 'approve' && action !== 'reject' && !confirm(`Confirm ${action}?`)) return;
    try {
      switch (action) {
        case 'block': await usersApi.block(userId); break;
        case 'unblock': await usersApi.unblock(userId); break;
        case 'promote': await usersApi.promote(userId); break;
        case 'demote': await usersApi.demote(userId); break;
        case 'delete': await usersApi.delete(userId); break;
        case 'approve': await usersApi.approve(userId); break;
        case 'reject': await usersApi.reject(userId, reason || ''); break;
      }
      loadUsers();
    } catch (err) {
      console.error('Action failed:', err);
    }
  };

  const availableDesks = desks.filter(d => !d.isBooked).length;
  const breadcrumb = [
    { label: 'Здания', view: 'buildings' as View, onClick: () => goHome() },
  ];
  if (selectedBuilding) {
    breadcrumb.push({ label: selectedBuilding.name, view: 'rooms' as View, onClick: () => setView('rooms') });
  }
  if (selectedRoom) {
    breadcrumb.push({ label: selectedRoom.name, view: 'desks' as View, onClick: () => setView('desks') });
  }

  return (
    <div className="min-h-screen bg-gradient-to-br from-slate-900 via-slate-800 to-slate-900">
      <header className="bg-white/5 backdrop-blur-md border-b border-white/10">
        <div className="max-w-7xl mx-auto py-4 px-4 sm:px-6 lg:px-8">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-4">
              <button onClick={goHome} className="flex items-center gap-2 hover:opacity-80 transition-opacity">
                <div className="w-10 h-10 bg-gradient-to-r from-purple-500 to-indigo-500 rounded-xl flex items-center justify-center">
                  <svg className="w-6 h-6 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
                  </svg>
                </div>
                <h1 className="text-2xl font-bold text-white">HotDesk</h1>
              </button>
              <span className="text-gray-400">|</span>
              <span className="text-gray-300">
                {user?.fullName || user?.username} 
                <span className="ml-2 px-2 py-0.5 bg-purple-500/20 text-purple-300 text-xs rounded-full">
                  {user?.role}
                </span>
              </span>
            </div>
            <div className="flex items-center gap-3">
              <button
                onClick={() => { 
                  if (isAdmin) {
                    loadAllBookings(); 
                  } else {
                    loadMyBookings(); 
                  }
                  goToView('myBookings'); 
                }}
                className={`px-4 py-2 rounded-lg transition-all ${view === 'myBookings' ? 'bg-purple-500/20 text-purple-300' : 'bg-white/5 text-gray-300 hover:bg-white/10'}`}
              >
                {isAdmin ? 'Брони' : 'Мои брони'}
              </button>
              {isAdmin && (
                <button
                  onClick={() => { loadUsers(); goToView('users'); }}
                  className={`px-4 py-2 rounded-lg transition-all ${view === 'users' ? 'bg-purple-500/20 text-purple-300' : 'bg-white/5 text-gray-300 hover:bg-white/10'}`}
                >
                  Пользователи
                </button>
              )}
              <button
                onClick={logout}
                className="bg-white/5 text-gray-300 py-2 px-4 rounded-lg hover:bg-white/10 transition-all"
              >
                Выход
              </button>
            </div>
          </div>
        </div>
      </header>

      {(view !== 'buildings' || selectedBuilding || selectedRoom) && (
        <div className="max-w-7xl mx-auto px-4 pt-4">
          <button
            onClick={goBack}
            className="flex items-center gap-2 text-gray-400 hover:text-white transition-colors mb-2"
          >
            <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 19l-7-7 7-7" />
            </svg>
            Назад
          </button>
        </div>
      )}

      {view !== 'myBookings' && view !== 'users' && breadcrumb.length > 1 && (
        <div className="max-w-7xl mx-auto px-4 pt-2">
          <nav className="flex items-center gap-2 text-sm">
            {breadcrumb.map((item, idx) => (
              <React.Fragment key={idx}>
                {idx > 0 && <span className="text-gray-500">/</span>}
                <button
                  onClick={item.onClick}
                  className={`hover:text-white transition-colors ${idx === breadcrumb.length - 1 ? 'text-white font-medium' : 'text-gray-400'}`}
                >
                  {item.label}
                </button>
              </React.Fragment>
            ))}
          </nav>
        </div>
      )}

      <main className="max-w-7xl mx-auto py-6 sm:px-6 lg:px-8">
        {view === 'users' && isAdmin && (
          <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-6 mb-6">
            <h2 className="text-xl font-bold text-white mb-4">Управление пользователями</h2>
            <div className="overflow-x-auto">
              <table className="w-full">
                <thead>
                  <tr className="text-gray-400 text-sm border-b border-white/10">
                    <th className="text-left py-3 px-4">Пользователь</th>
                    <th className="text-left py-3 px-4">Email</th>
                    <th className="text-left py-3 px-4">Роль</th>
                    <th className="text-left py-3 px-4">Статус</th>
                    <th className="text-left py-3 px-4">Регистрация</th>
                    <th className="text-left py-3 px-4">Действия</th>
                  </tr>
                </thead>
                <tbody>
                  {users.map((u) => (
                    <tr key={u.id} className="border-b border-white/5 hover:bg-white/5">
                      <td className="py-3 px-4 text-white">{u.fullName || u.username}</td>
                      <td className="py-3 px-4 text-gray-400">{u.email}</td>
                      <td className="py-3 px-4">
                        <span className={`px-2 py-1 rounded-full text-xs ${u.role === 'Admin' ? 'bg-purple-500/20 text-purple-300' : 'bg-blue-500/20 text-blue-300'}`}>
                          {u.role}
                        </span>
                      </td>
                      <td className="py-3 px-4">
                        <span className={`px-2 py-1 rounded-full text-xs ${u.isBlocked ? 'bg-red-500/20 text-red-300' : 'bg-green-500/20 text-green-300'}`}>
                          {u.isBlocked ? 'Заблокирован' : 'Активен'}
                        </span>
                      </td>
                      <td className="py-3 px-4">
                        <span className={`px-2 py-1 rounded-full text-xs ${
                          u.status === 'Pending' ? 'bg-yellow-500/20 text-yellow-300' :
                          u.status === 'Approved' ? 'bg-green-500/20 text-green-300' :
                          u.status === 'Rejected' ? 'bg-red-500/20 text-red-300' :
                          'bg-gray-500/20 text-gray-300'
                        }`}>
                          {u.status === 'Pending' ? 'Ожидает' :
                           u.status === 'Approved' ? 'Подтверждён' :
                           u.status === 'Rejected' ? 'Отклонён' :
                           u.status || 'N/A'}
                        </span>
                      </td>
                      <td className="py-3 px-4">
                        <div className="flex gap-2 flex-wrap">
                          {u.status === 'Pending' && (
                            <>
                              <button 
                                onClick={() => handleUserAction(u.id, 'approve')} 
                                className="text-green-400 hover:text-green-300 text-sm font-medium"
                              >
                                ✓ Подтвердить
                              </button>
                              <button 
                                onClick={() => {
                                  const reason = prompt('Причина отклонения:');
                                  if (reason) handleUserAction(u.id, 'reject', reason);
                                }} 
                                className="text-red-400 hover:text-red-300 text-sm font-medium"
                              >
                                ✗ Отклонить
                              </button>
                            </>
                          )}
                          {u.isBlocked ? (
                            <button onClick={() => handleUserAction(u.id, 'unblock')} className="text-green-400 hover:text-green-300 text-sm">Разблокировать</button>
                          ) : (
                            u.status === 'Approved' && (
                              <button onClick={() => handleUserAction(u.id, 'block')} className="text-yellow-400 hover:text-yellow-300 text-sm">Заблокировать</button>
                            )
                          )}
                          {u.role === 'Admin' ? (
                            <button onClick={() => handleUserAction(u.id, 'demote')} className="text-blue-400 hover:text-blue-300 text-sm">Понизить</button>
                          ) : (
                            u.status === 'Approved' && (
                              <button onClick={() => handleUserAction(u.id, 'promote')} className="text-purple-400 hover:text-purple-300 text-sm">Назначить админом</button>
                            )
                          )}
                          <button onClick={() => handleUserAction(u.id, 'delete')} className="text-red-400 hover:text-red-300 text-sm">Удалить</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {view === 'myBookings' ? (
          <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-6">
            <div className="flex justify-between items-center mb-4">
              <h2 className="text-xl font-bold text-white">
                {isAdmin ? 'Управление бронированиями' : 'Мои бронирования'}
              </h2>
              {isAdmin && (
                <button
                  onClick={() => setShowCreateBooking(true)}
                  className="px-4 py-2 bg-gradient-to-r from-purple-600 to-indigo-600 text-white font-semibold rounded-xl hover:shadow-lg transition-all"
                >
                  + Создать бронь
                </button>
              )}
            </div>
            {isAdmin ? (
              allBookings.length === 0 ? (
                <p className="text-gray-400">Нет бронирований</p>
              ) : (
                <div className="space-y-4">
                  {Object.entries(allBookings.reduce((acc, booking) => {
                    const key = booking.userId;
                    if (!acc[key]) {
                      acc[key] = {
                        user: booking.userFullName || booking.userName,
                        bookings: []
                      };
                    }
                    if (booking.status === 'Active') {
                      acc[key].bookings.push(booking);
                    }
                    return acc;
                  }, {} as Record<number, { user: string; bookings: Booking[] }>))
                    .filter(([_, data]) => data.bookings.length > 0)
                    .sort((a, b) => a[1].user.localeCompare(b[1].user))
                    .map(([userId, data]) => (
                      <div key={userId} className="bg-white/5 rounded-lg border border-white/10">
                        <button
                          onClick={() => setExpandedUser(expandedUser === Number(userId) ? null : Number(userId))}
                          className="w-full p-4 flex justify-between items-center hover:bg-white/5 transition-colors"
                        >
                          <div className="flex items-center gap-3">
                            <div className="w-10 h-10 bg-purple-500/20 rounded-full flex items-center justify-center">
                              <span className="text-purple-300 font-semibold">
                                {data.user.charAt(0).toUpperCase()}
                              </span>
                            </div>
                            <div className="text-left">
                              <p className="text-white font-medium">{data.user}</p>
                              <p className="text-gray-400 text-sm">
                                {data.bookings.length} активных бронирований
                              </p>
                            </div>
                          </div>
                          <svg
                            className={`w-5 h-5 text-gray-400 transition-transform ${expandedUser === Number(userId) ? 'rotate-180' : ''}`}
                            fill="none"
                            stroke="currentColor"
                            viewBox="0 0 24 24"
                          >
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 9l-7 7-7-7" />
                          </svg>
                        </button>
                        
                        {expandedUser === Number(userId) && (
                          <div className="border-t border-white/10 p-4 space-y-2">
                            {data.bookings.map(booking => (
                              <div key={booking.id} className="bg-white/5 p-3 rounded-lg border border-white/10">
                                <div className="flex justify-between items-start">
                                  <div>
                                    <p className="text-white font-medium">
                                      Стол #{booking.deskNumber} - {booking.roomName}
                                    </p>
                                    <p className="text-gray-400 text-sm">
                                      {new Date(booking.bookingDate).toLocaleDateString('ru-RU')}
                                      {booking.isAllDay ? ' (весь день)' : ` ${booking.startTime}-${booking.endTime}`}
                                    </p>
                                    <p className="text-gray-400 text-sm">{booking.buildingName}</p>
                                    <span className="inline-block mt-2 px-2 py-1 rounded-full text-xs bg-green-500/20 text-green-300">
                                      Подтверждено
                                    </span>
                                  </div>
                                  <button
                                    onClick={() => handleAdminCancelBooking(booking.id, data.user)}
                                    className="text-red-400 hover:text-red-300 text-sm px-3 py-1 bg-red-500/20 rounded-lg"
                                  >
                                    Отменить
                                  </button>
                                </div>
                              </div>
                            ))}
                          </div>
                        )}
                      </div>
                    ))
                  }
                </div>
              )
            ) : (
              myBookings.length === 0 ? (
                <p className="text-gray-400">У вас пока нет бронирований</p>
              ) : (
                <div className="space-y-3">
                  {myBookings.map(booking => (
                    <div key={booking.id} className="bg-white/5 p-4 rounded-lg border border-white/10">
                      <div className="flex justify-between items-start">
                        <div>
                          <p className="text-white font-medium">
                            Стол #{booking.deskNumber} - {booking.roomName}
                          </p>
                          <p className="text-gray-400 text-sm">
                            {new Date(booking.bookingDate).toLocaleDateString('ru-RU')}
                            {booking.isAllDay ? ' (весь день)' : ` ${booking.startTime}-${booking.endTime}`}
                          </p>
                          <p className="text-gray-400 text-sm">{booking.buildingName}</p>
                          <span className={`inline-block mt-2 px-2 py-1 rounded-full text-xs ${
                            booking.status === 'Active' ? 'bg-green-500/20 text-green-300' :
                            booking.status === 'Pending' ? 'bg-yellow-500/20 text-yellow-300' :
                            booking.status === 'Cancelled' ? 'bg-red-500/20 text-red-300' :
                            'bg-gray-500/20 text-gray-300'
                          }`}>
                            {booking.status === 'Active' ? 'Подтверждено' :
                             booking.status === 'Pending' ? 'Ожидает подтверждения' :
                             booking.status === 'Cancelled' ? 'Отменено' :
                             booking.status === 'Completed' ? 'Завершено' : booking.status}
                          </span>
                        </div>
                        {booking.status === 'Active' && new Date(booking.bookingDate) >= new Date(new Date().setHours(0,0,0,0)) && (
                          <button
                            onClick={() => handleCancelBooking(booking.id)}
                            className="text-red-400 hover:text-red-300 text-sm px-3 py-1 bg-red-500/20 rounded-lg"
                          >
                            Отменить
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              )
            )}
          </div>
        ) : view === 'buildings' ? (
          <div className="space-y-6">
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
              {buildings.map((building) => (
                <div
                  key={building.id}
                  onClick={() => handleBuildingClick(building)}
                  className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl overflow-hidden cursor-pointer hover:border-purple-500/50 transition-all hover:scale-[1.02]"
                >
                  <div className="h-40 bg-gradient-to-br from-purple-500/20 to-indigo-500/20 relative">
                    {building.photoUrl && (
                      <img src={building.photoUrl} alt={building.name} className="w-full h-full object-cover" />
                    )}
                    <div className="absolute inset-0 bg-gradient-to-t from-black/60 to-transparent" />
                    <div className="absolute bottom-3 left-4 right-4">
                      <h3 className="text-xl font-bold text-white">{building.name}</h3>
                      <p className="text-gray-300 text-sm">{building.address}</p>
                    </div>
                  </div>
                  <div className="p-4">
                    <div className="flex justify-between text-sm">
                      <span className="text-gray-400">Залов: {building.roomsCount}</span>
                      <span className="text-green-400">Свободно: {building.availableDesksToday}</span>
                    </div>
                    <div className="text-gray-500 text-xs mt-2">
                      {building.workStart} - {building.workEnd}
                    </div>
                  </div>
                </div>
              ))}
            </div>
            
            {isAdmin && (
              <div className="flex justify-center">
                {!showCreateBuilding ? (
                  <button
                    onClick={() => setShowCreateBuilding(true)}
                    className="bg-gradient-to-r from-purple-600 to-indigo-600 text-white py-3 px-6 rounded-xl"
                  >
                    + Добавить здание
                  </button>
                ) : (
                  <div className="bg-white/5 border border-white/10 rounded-2xl p-6 w-full max-w-md">
                    <h3 className="text-lg font-bold text-white mb-4">Новое здание</h3>
                    <input
                      placeholder="Название"
                      value={newBuilding.name}
                      onChange={(e) => setNewBuilding({...newBuilding, name: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <input
                      placeholder="Адрес"
                      value={newBuilding.address}
                      onChange={(e) => setNewBuilding({...newBuilding, address: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <input
                      placeholder="URL фото"
                      value={newBuilding.photoUrl}
                      onChange={(e) => setNewBuilding({...newBuilding, photoUrl: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <div className="flex gap-3">
                      <button onClick={handleCreateBuilding} className="flex-1 bg-green-600 text-white py-2 rounded-lg">Создать</button>
                      <button onClick={() => setShowCreateBuilding(false)} className="flex-1 bg-gray-600 text-white py-2 rounded-lg">Отмена</button>
                    </div>
                  </div>
                )}
              </div>
            )}
          </div>
        ) : view === 'rooms' && selectedBuilding ? (
          <div className="space-y-6">
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
              {rooms.map((room) => (
                <div
                  key={room.id}
                  onClick={() => handleRoomClick(room)}
                  className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl overflow-hidden cursor-pointer hover:border-purple-500/50 transition-all hover:scale-[1.02]"
                >
                  <div className="h-32 bg-gradient-to-br from-purple-500/20 to-indigo-500/20 relative">
                    {room.photoUrl && (
                      <img src={room.photoUrl} alt={room.name} className="w-full h-full object-cover" />
                    )}
                    <div className="absolute inset-0 bg-gradient-to-t from-black/60 to-transparent" />
                    <div className="absolute bottom-3 left-4">
                      <h3 className="text-lg font-bold text-white">{room.name}</h3>
                    </div>
                  </div>
                  <div className="p-4">
                    <p className="text-gray-400 text-sm mb-2">{room.description}</p>
                    <div className="flex justify-between text-sm">
                      <span className="text-gray-400">Столов: {room.desksCount}</span>
                      <span className="text-green-400">Столов: {room.availableDesksToday}/{room.desksCount}</span>
                    </div>
                  </div>
                </div>
              ))}
            </div>

            {isAdmin && (
              <div className="flex flex-wrap gap-4">
                {!showCreateRoom ? (
                  <button
                    onClick={() => setShowCreateRoom(true)}
                    className="bg-gradient-to-r from-purple-600 to-indigo-600 text-white py-3 px-6 rounded-xl"
                  >
                    + Добавить зал
                  </button>
                ) : (
                  <div className="bg-white/5 border border-white/10 rounded-2xl p-6">
                    <h3 className="text-lg font-bold text-white mb-4">Новый зал</h3>
                    <input
                      placeholder="Название"
                      value={newRoom.name}
                      onChange={(e) => setNewRoom({...newRoom, name: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <input
                      placeholder="Описание"
                      value={newRoom.description}
                      onChange={(e) => setNewRoom({...newRoom, description: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <input
                      placeholder="URL фото"
                      value={newRoom.photoUrl}
                      onChange={(e) => setNewRoom({...newRoom, photoUrl: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <div className="flex gap-3">
                      <button onClick={handleCreateRoom} className="flex-1 bg-green-600 text-white py-2 rounded-lg">Создать</button>
                      <button onClick={() => setShowCreateRoom(false)} className="flex-1 bg-gray-600 text-white py-2 rounded-lg">Отмена</button>
                    </div>
                  </div>
                )}

                {!showCreateEquipment ? (
                  <button
                    onClick={() => setShowCreateEquipment(true)}
                    className="bg-blue-600 text-white py-3 px-6 rounded-xl"
                  >
                    + Добавить оборудование
                  </button>
                ) : (
                  <div className="bg-white/5 border border-white/10 rounded-2xl p-6">
                    <h3 className="text-lg font-bold text-white mb-4">Новое оборудование</h3>
                    <input
                      placeholder="Название"
                      value={newEquipment.name}
                      onChange={(e) => setNewEquipment({...newEquipment, name: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <select
                      id="equipment-type"
                      value={newEquipment.type}
                      onChange={(e) => setNewEquipment({...newEquipment, type: e.target.value})}
                      className="w-full mb-3 px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white"
                    >
                      <option value="Laptop" className="bg-slate-700">Ноутбук</option>
                      <option value="Monitor" className="bg-slate-700">Монитор</option>
                      <option value="Headphones" className="bg-slate-700">Наушники</option>
                      <option value="Other" className="bg-slate-700">Другое</option>
                    </select>
                    <label className="block text-gray-400 text-sm mb-1">Количество</label>
                    <input
                      type="number"
                      placeholder="Количество"
                      min="1"
                      value={newEquipment.totalQuantity}
                      onChange={(e) => setNewEquipment({...newEquipment, totalQuantity: parseInt(e.target.value)})}
                      className="w-full mb-3 px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                    <div className="flex gap-3">
                      <button onClick={handleCreateEquipment} className="flex-1 bg-green-600 text-white py-2 rounded-lg">Создать</button>
                      <button onClick={() => setShowCreateEquipment(false)} className="flex-1 bg-gray-600 text-white py-2 rounded-lg">Отмена</button>
                    </div>
                  </div>
                )}
              </div>
            )}

            {isAdmin && equipment.length > 0 && (
              <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-6">
                <h3 className="text-lg font-bold text-white mb-4">Оборудование в здании</h3>
                <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                  {equipment.map((eq) => (
                    <div key={eq.id} className="bg-white/5 p-4 rounded-lg border border-white/10">
                      <div className="flex justify-between items-start mb-2">
                        <div className="flex-1">
                          <p className="text-white font-medium">{eq.name}</p>
                          <p className="text-gray-400 text-sm">{eq.type}</p>
                          <div className="flex items-center gap-4 mt-1">
                            <span className="text-green-400 text-sm">
                              Доступно: {eq.availableQuantity}/{eq.totalQuantity}
                            </span>
                          </div>
                        </div>
                        <div className="flex gap-2">
                          <button
                            onClick={() => handleEditEquipment(eq)}
                            className="text-blue-400 hover:text-blue-300 text-sm"
                          >
                            Изменить
                          </button>
                          <button
                            onClick={() => handleDeleteEquipment(eq.id)}
                            className="text-red-400 hover:text-red-300 text-sm"
                          >
                            Удалить
                          </button>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        ) : view === 'desks' && selectedRoom ? (
          <div className="space-y-6">
            {!isAdmin && (
              <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-6">
                <div className="flex flex-wrap items-center gap-4">
                  <div>
                    <label className="block text-gray-400 text-sm mb-1">Дата</label>
                    <input
                      type="date"
                      value={selectedDate}
                      onChange={(e) => setSelectedDate(e.target.value)}
                      min={new Date().toISOString().split('T')[0]}
                      className="px-4 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                  </div>
                  
                  <div className="flex items-center gap-2">
                    <label className="text-gray-400 text-sm">Фильтры:</label>
                    <select
                       id="filter-monitor"
                       value={filters.hasMonitor === undefined ? '' : filters.hasMonitor.toString()}
                       onChange={(e) => setFilters({ ...filters, hasMonitor: e.target.value === '' ? undefined : e.target.value === 'true' })}
                       className="px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white text-sm"
                    >
                       <option value="" className="bg-slate-700">Монитор</option>
                       <option value="true" className="bg-slate-700">Есть</option>
                       <option value="false" className="bg-slate-700">Нет</option>
                    </select>
                     
                    <select
                       id="filter-headphones"
                       value={filters.hasHeadphones === undefined ? '' : filters.hasHeadphones.toString()}
                       onChange={(e) => setFilters({ ...filters, hasHeadphones: e.target.value === '' ? undefined : e.target.value === 'true' })}
                       className="px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white text-sm"
                    >
                       <option value="" className="bg-slate-700">Наушники</option>
                       <option value="true" className="bg-slate-700">Есть</option>
                       <option value="false" className="bg-slate-700">Нет</option>
                    </select>
                     
                    <select
                       id="filter-desk"
                       value={filters.hasStandingDesk === undefined ? '' : filters.hasStandingDesk.toString()}
                       onChange={(e) => setFilters({ ...filters, hasStandingDesk: e.target.value === '' ? undefined : e.target.value === 'true' })}
                       className="px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white text-sm"
                    >
                       <option value="" className="bg-slate-700">Тип стола</option>
                       <option value="true" className="bg-slate-700">Стоячий</option>
                       <option value="false" className="bg-slate-700">Обычный</option>
                    </select>
                  </div>
                  
                  <div className="ml-auto">
                    <p className="text-gray-400 text-sm">Доступно</p>
                    <p className="text-2xl font-bold text-green-400">{availableDesks} / {desks.length}</p>
                  </div>
                </div>
              </div>
            )}
            
            {isAdmin && (
              <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-6">
                {editingDesk ? (
                  <>
                    <h3 className="text-lg font-bold text-white mb-4">
                      Редактирование стола #{editingDesk.number}
                    </h3>
                    <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                      <input
                        type="number"
                        placeholder="Номер стола"
                        value={newDesk.number}
                        onChange={(e) => setNewDesk({...newDesk, number: parseInt(e.target.value)})}
                        className="px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                      />
                      <select
                        value={newDesk.monitorSize}
                        onChange={(e) => setNewDesk({...newDesk, monitorSize: e.target.value})}
                        className="px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white"
                      >
                        <option value="0" className="bg-slate-700">Без монитора</option>
                        <option value="21" className="bg-slate-700">21"</option>
                        <option value="24" className="bg-slate-700">24"</option>
                        <option value="27" className="bg-slate-700">27"</option>
                        <option value="32" className="bg-slate-700">32"</option>
                      </select>
                      <label className="flex items-center gap-2 text-gray-300">
                        <input
                          type="checkbox"
                          checked={newDesk.hasHeadphones}
                          onChange={(e) => setNewDesk({...newDesk, hasHeadphones: e.target.checked})}
                          className="w-4 h-4"
                        />
                        Наушники
                      </label>
                      <label className="flex items-center gap-2 text-gray-300">
                        <input
                          type="checkbox"
                          checked={newDesk.hasStandingDesk}
                          onChange={(e) => setNewDesk({...newDesk, hasStandingDesk: e.target.checked})}
                          className="w-4 h-4"
                        />
                        Стоячий
                      </label>
                    </div>
                    <div className="mt-4">
                      <input
                        type="text"
                        placeholder="Заметки"
                        value={newDesk.notes}
                        onChange={(e) => setNewDesk({...newDesk, notes: e.target.value})}
                        className="w-full px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                      />
                    </div>
                    <div className="flex gap-3 mt-4">
                      <button 
                        onClick={handleUpdateDesk} 
                        className="bg-green-600 text-white py-2 px-6 rounded-lg hover:bg-green-500 transition-colors"
                      >
                        Сохранить
                      </button>
                      <button 
                        onClick={handleCancelEdit} 
                        className="bg-gray-600 text-white py-2 px-6 rounded-lg hover:bg-gray-500 transition-colors"
                      >
                        Отменить
                      </button>
                    </div>
                  </>
                ) : (
                  <>
                    <h3 className="text-lg font-bold text-white mb-4">Управление столами</h3>
                    <p className="text-gray-400 text-sm mb-4">
                      Выберите стол для редактирования или создайте новый
                    </p>
                  </>
                )}
              </div>
            )}

        {isAdmin && (
          <div className="mb-6">
            {!showCreateDesk ? (
                  <button
                    onClick={() => setShowCreateDesk(true)}
                    className="bg-gradient-to-r from-purple-600 to-indigo-600 text-white py-3 px-6 rounded-xl"
                  >
                    + Добавить стол
                  </button>
                ) : (
                  <div className="bg-white/5 border border-white/10 rounded-2xl p-6">
                    <h3 className="text-lg font-bold text-white mb-4">Новый стол</h3>
                    <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                      <input
                        type="number"
                        placeholder="Номер стола"
                        value={newDesk.number}
                        onChange={(e) => setNewDesk({...newDesk, number: parseInt(e.target.value)})}
                        className="px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                      />
                      <select
                        id="desk-monitor-size"
                        value={newDesk.monitorSize}
                        onChange={(e) => setNewDesk({...newDesk, monitorSize: e.target.value})}
                        className="px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white"
                      >
                        <option value="0" className="bg-slate-700">Без монитора</option>
                        <option value="21" className="bg-slate-700">21"</option>
                        <option value="24" className="bg-slate-700">24"</option>
                        <option value="27" className="bg-slate-700">27"</option>
                        <option value="32" className="bg-slate-700">32"</option>
                      </select>
                      <label className="flex items-center gap-2 text-gray-300">
                        <input
                          type="checkbox"
                          checked={newDesk.hasHeadphones}
                          onChange={(e) => setNewDesk({...newDesk, hasHeadphones: e.target.checked})}
                          className="w-4 h-4"
                        />
                        Наушники
                      </label>
                      <label className="flex items-center gap-2 text-gray-300">
                        <input
                          type="checkbox"
                          checked={newDesk.hasStandingDesk}
                          onChange={(e) => setNewDesk({...newDesk, hasStandingDesk: e.target.checked})}
                          className="w-4 h-4"
                        />
                        Стоячий
                      </label>
                    </div>
                    <div className="mt-4">
                      <input
                        type="text"
                        placeholder="Заметки (необязательно)"
                        value={newDesk.notes}
                        onChange={(e) => setNewDesk({...newDesk, notes: e.target.value})}
                        className="w-full px-3 py-2 bg-white/10 border border-white/20 rounded-lg text-white"
                      />
                    </div>
                    <div className="flex gap-3 mt-4">
                      <button onClick={handleCreateDesk} className="bg-green-600 text-white py-2 px-6 rounded-lg">Создать</button>
                      <button onClick={() => setShowCreateDesk(false)} className="bg-gray-600 text-white py-2 px-6 rounded-lg">Отмена</button>
                    </div>
                  </div>
                )}
              </div>
            )}

            <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-4">
              {desks.map((desk) => (
                <DeskCard
                  key={desk.id}
                  desk={desk}
                  isAdmin={isAdmin}
                  selectedDate={selectedDate}
                  workStart={selectedBuilding?.workStart || '08:00'}
                  workEnd={selectedBuilding?.workEnd || '20:00'}
                  equipment={equipment}
                  onBookSuccess={() => loadDesks()}
                  onDeleteSuccess={() => loadDesks()}
                  onEdit={handleEditDesk}
                  isEditing={editingDesk?.id === desk.id}
                />
              ))}
            </div>
          </div>
        ) : null}
      </main>

      {/* Modal: Create Booking for User (Admin only) */}
      {showCreateBooking && isAdmin && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-800 border border-white/20 rounded-2xl p-6 max-w-2xl w-full max-h-[90vh] overflow-y-auto">
            <div className="flex justify-between items-center mb-6">
              <h3 className="text-xl font-bold text-white">Создать бронирование</h3>
              <button
                onClick={() => {
                  setShowCreateBooking(false);
                  setModalSelectedBuilding(null);
                  setModalSelectedRoom(null);
                  setModalRooms([]);
                  setModalDesks([]);
                  setModalEquipment([]);
                  setSelectedModalEquipment([]);
                }}
                className="text-gray-400 hover:text-white"
              >
                ✕
              </button>
            </div>
            
            <div className="space-y-4">
              <div>
                <label className="block text-gray-300 text-sm font-medium mb-2">Пользователь *</label>
                <select
                  value={newBooking.userId}
                  onChange={(e) => {
                    setNewBooking(prev => ({ ...prev, userId: Number(e.target.value) }));
                  }}
                  className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                >
                  <option value={0} className="bg-slate-700">Выберите пользователя</option>
                  {users
                    .filter(u => u.status === 'Approved' && !u.isBlocked && u.role !== 'Admin')
                    .map(u => (
                      <option key={u.id} value={u.id} className="bg-slate-700">
                        {u.fullName || u.username} ({u.email})
                      </option>
                    ))
                  }
                </select>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-gray-300 text-sm font-medium mb-2">Здание *</label>
                  <select
                    value={modalSelectedBuilding?.id || 0}
                    onChange={async (e) => {
                      const bld = buildings.find(b => b.id === Number(e.target.value));
                      setModalSelectedBuilding(bld || null);
                      setModalSelectedRoom(null);
                      setNewBooking(prev => ({ ...prev, deskId: 0 }));
                      setSelectedModalEquipment([]);
                      if (bld) {
                        const data = await roomsApi.getByBuilding(bld.id);
                        setModalRooms(data);
                        setModalDesks([]);
                        const eqData = await equipmentApi.getByBuilding(bld.id);
                        setModalEquipment(eqData);
                      } else {
                        setModalEquipment([]);
                      }
                    }}
                    className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                  >
                    <option value={0} className="bg-slate-700">Выберите здание</option>
                    {buildings.map(b => (
                      <option key={b.id} value={b.id} className="bg-slate-700">
                        {b.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-gray-300 text-sm font-medium mb-2">Комната *</label>
                  <select
                    value={modalSelectedRoom?.id || 0}
                    onChange={async (e) => {
                      const rm = modalRooms.find(r => r.id === Number(e.target.value));
                      setModalSelectedRoom(rm || null);
                      setNewBooking(prev => ({ ...prev, deskId: 0 }));
                      if (rm) {
                        const data = await desksApi.getAll({ roomId: rm.id, date: newBooking.bookingDate });
                        setModalDesks(data);
                      } else {
                        setModalDesks([]);
                      }
                    }}
                    className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                    disabled={!modalSelectedBuilding}
                  >
                    <option value={0} className="bg-slate-700">Выберите комнату</option>
                    {modalRooms
                      .filter(r => r.buildingId === modalSelectedBuilding?.id)
                      .map(r => (
                        <option key={r.id} value={r.id} className="bg-slate-700">
                          {r.name}
                        </option>
                      ))
                    }
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-gray-300 text-sm font-medium mb-2">Стол *</label>
                <select
                  value={newBooking.deskId}
                  onChange={(e) => setNewBooking({ ...newBooking, deskId: Number(e.target.value) })}
                  className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                  disabled={!modalSelectedRoom}
                >
                  <option value={0} className="bg-slate-700">Выберите стол</option>
                  {modalDesks
                    .filter(d => d.roomId === modalSelectedRoom?.id)
                    .map(d => (
                      <option key={d.id} value={d.id} className="bg-slate-700">
                        Стол #{d.number} {d.hasMonitor ? '(+Монитор)' : ''} {d.hasHeadphones ? '(+Наушники)' : ''}
                      </option>
                    ))
                  }
                </select>
              </div>

              <div>
                <label className="block text-gray-300 text-sm font-medium mb-2">Дата *</label>
                <input
                  type="date"
                  value={newBooking.bookingDate}
                  onChange={(e) => setNewBooking({ ...newBooking, bookingDate: e.target.value })}
                  min={new Date().toISOString().split('T')[0]}
                  className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                />
              </div>

              <div className="flex items-center gap-2">
                <input
                  type="checkbox"
                  id="allDay"
                  checked={newBooking.isAllDay}
                  onChange={(e) => setNewBooking({ ...newBooking, isAllDay: e.target.checked })}
                  className="w-4 h-4 rounded border-white/20 bg-white/10 text-purple-500 focus:ring-purple-500"
                />
                <label htmlFor="allDay" className="text-gray-300 text-sm">
                  Весь день
                </label>
              </div>

              {!newBooking.isAllDay && (
                <div className="grid grid-cols-2 gap-4">
                  <div>
                    <label className="block text-gray-300 text-sm font-medium mb-2">Время начала</label>
                    <input
                      type="time"
                      value={newBooking.startTime}
                      onChange={(e) => setNewBooking({ ...newBooking, startTime: e.target.value })}
                      className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                  </div>
                  <div>
                    <label className="block text-gray-300 text-sm font-medium mb-2">Время окончания</label>
                    <input
                      type="time"
                      value={newBooking.endTime}
                      onChange={(e) => setNewBooking({ ...newBooking, endTime: e.target.value })}
                      className="w-full px-4 py-3 bg-white/10 border border-white/20 rounded-lg text-white"
                    />
                  </div>
                </div>
              )}

              {modalEquipment.length > 0 && (
                <div className="mt-4">
                  <label className="block text-gray-300 text-sm font-medium mb-2">Оборудование</label>
                  <div className="space-y-2 max-h-40 overflow-y-auto">
                    {modalEquipment.map(eq => (
                      <div key={eq.id} className="flex items-center justify-between bg-white/5 p-2 rounded-lg">
                        <span className="text-white text-sm">{eq.name}</span>
                        <div className="flex items-center gap-2">
                          <span className="text-gray-400 text-xs">Доступно: {eq.availableQuantity}</span>
                          <input
                            type="checkbox"
                            checked={selectedModalEquipment.some(e => e.equipmentId === eq.id)}
                            onChange={(e) => {
                              if (e.target.checked) {
                                setSelectedModalEquipment([...selectedModalEquipment, { equipmentId: eq.id, quantity: 1 }]);
                              } else {
                                setSelectedModalEquipment(selectedModalEquipment.filter(e => e.equipmentId !== eq.id));
                              }
                            }}
                            disabled={eq.availableQuantity === 0}
                            className="w-4 h-4"
                          />
                        </div>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>

            <div className="flex gap-4 mt-6">
              <button
                onClick={handleCreateBookingForUser}
                className="flex-1 px-4 py-3 bg-gradient-to-r from-green-600 to-emerald-600 text-white font-semibold rounded-xl hover:shadow-lg transition-all"
              >
                Создать
              </button>
              <button
                onClick={() => {
                  setShowCreateBooking(false);
                  setModalSelectedBuilding(null);
                  setModalSelectedRoom(null);
                  setModalRooms([]);
                  setModalDesks([]);
                }}
                className="flex-1 px-4 py-3 bg-gray-600 text-white font-semibold rounded-xl hover:bg-gray-500 transition-all"
              >
                Отмена
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default Dashboard;
