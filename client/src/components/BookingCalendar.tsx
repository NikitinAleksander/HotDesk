import { useState, useEffect } from 'react';
import type { Booking } from '../api/api';
import { bookingsApi } from '../api/api';

interface BookingCalendarProps {
  isAdmin?: boolean;
  onDateSelect?: (date: string) => void;
}

const BookingCalendar: React.FC<BookingCalendarProps> = ({ isAdmin, onDateSelect }) => {
  const [bookings, setBookings] = useState<Booking[]>([]);
  const [currentDate, setCurrentDate] = useState(new Date());
  const [showMyBookingsList, setShowMyBookingsList] = useState(false);

  const year = currentDate.getFullYear();
  const month = currentDate.getMonth();

  const firstDay = new Date(year, month, 1);
  const lastDay = new Date(year, month + 1, 0);
  const startPadding = firstDay.getDay() === 0 ? 6 : firstDay.getDay() - 1;
  const daysInMonth = lastDay.getDate();

  const days: (number | null)[] = [];
  for (let i = 0; i < startPadding; i++) days.push(null);
  for (let i = 1; i <= daysInMonth; i++) days.push(i);

  useEffect(() => {
    loadBookings();
  }, [year, month]);

  const loadBookings = async () => {
    try {
      const data = isAdmin 
        ? await bookingsApi.getAll(new Date(year, month, 1).toISOString().split('T')[0])
        : await bookingsApi.getMy();
      setBookings(data);
    } catch (err) {
      console.error('Failed to load bookings:', err);
    }
  };

  const getBookingsForDay = (day: number) => {
    const dateStr = new Date(year, month, day).toISOString().split('T')[0];
    return bookings.filter(b => b.bookingDate === dateStr && b.status === 'Active');
  };

  const handleDayClick = (day: number) => {
    if (!onDateSelect) return;
    const y = currentDate.getFullYear();
    const m = String(currentDate.getMonth() + 1).padStart(2, '0');
    const d = String(day).padStart(2, '0');
    const dateStr = `${y}-${m}-${d}`;
    onDateSelect(dateStr);
  };

  const handleCancel = async (bookingId: number) => {
    if (!confirm('Cancel this booking?')) return;
    try {
      await bookingsApi.cancel(bookingId);
      loadBookings();
    } catch (err) {
      console.error('Failed to cancel:', err);
    }
  };

  const monthNames = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
  const dayNames = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

  const activeBookings = bookings.filter(b => b.status === 'Active');

  return (
    <div className="space-y-6">
      <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-4">
        <div className="flex justify-between items-center mb-4">
          <button
            onClick={() => setCurrentDate(new Date(year, month - 1, 1))}
            className="p-2 hover:bg-white/10 rounded-lg text-white"
          >
            ←
          </button>
          <h3 className="text-lg font-bold text-white">
            {monthNames[month]} {year}
          </h3>
          <button
            onClick={() => setCurrentDate(new Date(year, month + 1, 1))}
            className="p-2 hover:bg-white/10 rounded-lg text-white"
          >
            →
          </button>
        </div>

        <div className="grid grid-cols-7 gap-1 mb-2">
          {dayNames.map(day => (
            <div key={day} className="text-center text-gray-400 text-xs py-1">
              {day}
            </div>
          ))}
        </div>

        <div className="grid grid-cols-7 gap-1">
          {days.map((day, idx) => {
            const dayBookings = day ? getBookingsForDay(day) : [];
            const isToday = day === new Date().getDate() && 
                          month === new Date().getMonth() && 
                          year === new Date().getFullYear();
            const isPast = day && new Date(year, month, day) < new Date(new Date().setHours(0,0,0,0));
            const hasBooking = dayBookings.length > 0;

            return (
              <div
                key={idx}
                onClick={() => day && !isPast && handleDayClick(day)}
                className={`min-h-[60px] p-1 rounded-lg border cursor-pointer transition-all ${
                  day === null ? 'border-transparent' : 
                  isToday ? 'border-purple-500/50 bg-purple-500/10' : 
                  isPast ? 'border-white/5 bg-white/5 opacity-50' : 
                  hasBooking ? 'border-green-500/30 bg-green-500/5 hover:border-green-500/50' :
                  'border-white/10 hover:border-white/30'
                }`}
              >
                {day && (
                  <>
                    <div className={`text-xs ${isToday ? 'text-purple-400 font-bold' : hasBooking ? 'text-green-400' : 'text-gray-400'}`}>
                      {day}
                    </div>
                    <div className="space-y-1 mt-1">
                      {dayBookings.slice(0, 2).map(b => (
                        <div
                          key={b.id}
                          className={`text-[10px] px-1 py-0.5 rounded truncate ${
                            isAdmin ? 'bg-blue-500/30 text-blue-300' : 'bg-green-500/30 text-green-300'
                          }`}
                          title={`Desk #${b.deskNumber} ${b.startTime}-${b.endTime}`}
                        >
                          #{b.deskNumber} {b.isAllDay ? 'All day' : `${b.startTime}-${b.endTime}`}
                        </div>
                      ))}
                      {dayBookings.length > 2 && (
                        <div className="text-[10px] text-gray-500">+{dayBookings.length - 2} more</div>
                      )}
                    </div>
                  </>
                )}
              </div>
            );
          })}
        </div>
      </div>

      <div className="bg-white/5 backdrop-blur-sm border border-white/10 rounded-2xl p-4">
        <button
          onClick={() => setShowMyBookingsList(!showMyBookingsList)}
          className="w-full flex justify-between items-center text-white"
        >
          <span className="font-medium">My Bookings ({activeBookings.length})</span>
          <span className={`transform transition-transform ${showMyBookingsList ? 'rotate-180' : ''}`}>▼</span>
        </button>
        
        {showMyBookingsList && (
          <div className="mt-4 space-y-2 max-h-60 overflow-y-auto">
            {activeBookings.length === 0 ? (
              <p className="text-gray-400 text-sm">No bookings yet</p>
            ) : (
              activeBookings.map(b => (
                <div key={b.id} className="flex justify-between items-center bg-white/5 p-3 rounded-lg">
                  <div>
                    <p className="text-white text-sm font-medium">Desk #{b.deskNumber}</p>
                    <p className="text-gray-400 text-xs">
                      {new Date(b.bookingDate).toLocaleDateString()} 
                      {b.isAllDay ? ' (All day)' : ` ${b.startTime}-${b.endTime}`}
                      {b.buildingName && ` - ${b.buildingName}`}
                      {b.roomName && ` (${b.roomName})`}
                    </p>
                  </div>
                  <button
                    onClick={() => handleCancel(b.id)}
                    className="text-red-400 hover:text-red-300 text-xs px-3 py-1 bg-red-500/20 rounded-lg"
                  >
                    Cancel
                  </button>
                </div>
              ))
            )}
          </div>
        )}
      </div>
    </div>
  );
};

export default BookingCalendar;
