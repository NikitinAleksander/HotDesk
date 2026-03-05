import axios from 'axios';

const API_URL = '/api';

const api = axios.create({
  baseURL: API_URL,
});

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

export type LoginRequest = {
  username: string;
  password: string;
};

export type RegisterRequest = {
  username: string;
  password: string;
  fullName: string;
  email: string;
};

export type LoginResponse = {
  token: string;
  username: string;
  role: string;
  fullName: string;
  reason?: string | null;
};

export type Building = {
  id: number;
  name: string;
  address: string;
  photoUrl: string;
  workStart: string;
  workEnd: string;
  isActive: boolean;
  roomsCount: number;
  availableDesksToday: number;
};

export type Room = {
  id: number;
  buildingId: number;
  buildingName: string;
  name: string;
  description: string;
  photoUrl: string;
  capacity: number;
  isActive: boolean;
  desksCount: number;
  availableDesksToday: number;
};

export type Equipment = {
  id: number;
  buildingId: number;
  buildingName: string;
  name: string;
  type: string;
  totalQuantity: number;
  availableQuantity: number;
  isActive: boolean;
};

export type Desk = {
  id: number;
  roomId: number;
  roomName: string;
  buildingId: number;
  buildingName: string;
  number: number;
  hasMonitor: boolean;
  monitorSize: string;
  monitorCount: number;
  hasHeadphones: boolean;
  hasStandingDesk: boolean;
  notes: string | null;
  isBooked: boolean;
  isBookedPartially: boolean;
  bookedByUserId: number | null;
  bookedByUserName: string | null;
  bookedSlots: TimeSlot[];
  availableSlots: TimeSlot[];
};

export type TimeSlot = {
  start: string;
  end: string;
};

export type DeskFilter = {
  date?: string;
  roomId?: number;
  hasMonitor?: boolean;
  monitorSize?: string;
  monitorCount?: number;
  hasHeadphones?: boolean;
  hasStandingDesk?: boolean;
};

export type Booking = {
  id: number;
  userId: number;
  userName: string;
  userFullName: string;
  deskId: number;
  deskNumber: number;
  roomName: string;
  buildingName: string;
  bookingDate: string;
  startTime: string;
  endTime: string;
  isAllDay: boolean;
  status: string;
  cancellationReason?: string;
  createdAt: string;
  equipment: EquipmentItem[];
};

export type EquipmentItem = {
  id: number;
  name: string;
  quantity: number;
};

export type BookingRequest = {
  deskId: number;
  bookingDate: string;
  startTime: string;
  endTime: string;
  isAllDay: boolean;
  equipment: { equipmentId: number; quantity: number }[];
};

export type AdminBookingRequest = {
  userId: number;
  deskId: number;
  bookingDate: string;
  startTime: string;
  endTime: string;
  isAllDay: boolean;
  equipment: { equipmentId: number; quantity: number }[];
};

export type User = {
  id: number;
  username: string;
  fullName: string;
  email: string;
  role: string;
  isBlocked: boolean;
  status: string;
  rejectionReason?: string;
  createdAt: string;
};

export const authApi = {
  login: (data: LoginRequest) => 
    api.post<LoginResponse>('/auth/login', data).then(res => res.data),
  register: (data: RegisterRequest) => 
    api.post<LoginResponse>('/auth/register', data).then(res => res.data),
};

export const buildingsApi = {
  getAll: () =>
    api.get<Building[]>('/buildings').then(res => res.data),
  getById: (id: number) =>
    api.get<Building>(`/buildings/${id}`).then(res => res.data),
  getRooms: (id: number) =>
    api.get<Room[]>(`/buildings/${id}/rooms`).then(res => res.data),
  getEquipment: (id: number) =>
    api.get<Equipment[]>(`/buildings/${id}/equipment`).then(res => res.data),
  create: (data: Partial<Building>) =>
    api.post('/buildings', data).then(res => res.data),
  update: (id: number, data: Partial<Building>) =>
    api.put(`/buildings/${id}`, data).then(res => res.data),
  delete: (id: number) =>
    api.delete(`/buildings/${id}`).then(res => res.data),
};

export const roomsApi = {
  getByBuilding: (buildingId: number) =>
    api.get<Room[]>(`/rooms/${buildingId}`).then(res => res.data),
  getById: (id: number) =>
    api.get<Room>(`/rooms/room/${id}`).then(res => res.data),
  create: (data: Partial<Room>) =>
    api.post('/rooms', data).then(res => res.data),
  update: (id: number, data: Partial<Room>) =>
    api.put(`/rooms/${id}`, data).then(res => res.data),
  delete: (id: number) =>
    api.delete(`/rooms/${id}`).then(res => res.data),
};

export const equipmentApi = {
  getByBuilding: (buildingId: number) =>
    api.get<Equipment[]>(`/equipment/${buildingId}`).then(res => res.data),
  getById: (id: number) =>
    api.get<Equipment>(`/equipment/item/${id}`).then(res => res.data),
  create: (data: Partial<Equipment>) =>
    api.post('/equipment', data).then(res => res.data),
  update: (id: number, data: Partial<Equipment>) =>
    api.put(`/equipment/${id}`, data).then(res => res.data),
  delete: (id: number) =>
    api.delete(`/equipment/${id}`).then(res => res.data),
};

export const desksApi = {
  getAll: (filter?: DeskFilter) => 
    api.get<Desk[]>('/desks', { params: filter }).then(res => res.data),
  getById: (id: number) =>
    api.get<Desk>(`/desks/${id}`).then(res => res.data),
  create: (data: Partial<Desk>) =>
    api.post('/desks', data).then(res => res.data),
  update: (id: number, data: Partial<Desk>) =>
    api.put(`/desks/${id}`, data).then(res => res.data),
  delete: (id: number) =>
    api.delete(`/desks/${id}`).then(res => res.data),
  book: (deskId: number, data: BookingRequest) =>
    api.post(`/desks/${deskId}/book`, data).then(res => res.data),
  adminBook: (data: AdminBookingRequest) =>
    api.post('/desks/admin/book', data).then(res => res.data),
  adminCancelBooking: (bookingId: number) =>
    api.delete(`/desks/admin/booking/${bookingId}`).then(res => res.data),
};

export const bookingsApi = {
  getMy: () =>
    api.get<Booking[]>('/bookings').then(res => res.data),
  getAll: (date?: string) =>
    api.get<Booking[]>('/bookings/all', { params: { date } }).then(res => res.data),
  cancel: (id: number) =>
    api.delete(`/bookings/${id}`).then(res => res.data),
  requestCancel: (id: number) =>
    api.put(`/bookings/${id}/request-cancel`).then(res => res.data),
};

export const usersApi = {
  getAll: () =>
    api.get<User[]>('/users').then(res => res.data),
  getById: (id: number) =>
    api.get<User>(`/users/${id}`).then(res => res.data),
  update: (id: number, data: Partial<User>) =>
    api.put(`/users/${id}`, data).then(res => res.data),
  delete: (id: number) =>
    api.delete(`/users/${id}`).then(res => res.data),
  block: (id: number) =>
    api.post(`/users/${id}/block`).then(res => res.data),
  unblock: (id: number) =>
    api.post(`/users/${id}/unblock`).then(res => res.data),
  promote: (id: number) =>
    api.post(`/users/${id}/promote`).then(res => res.data),
  demote: (id: number) =>
    api.post(`/users/${id}/demote`).then(res => res.data),
  approve: (id: number) =>
    api.post(`/users/${id}/approve`).then(res => res.data),
  reject: (id: number, reason: string) =>
    api.post(`/users/${id}/reject`, { reason }).then(res => res.data),
};

export default api;
