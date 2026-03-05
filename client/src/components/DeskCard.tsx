import { useState, useEffect } from 'react';
import type { Desk, BookingRequest, Equipment } from '../api/api';
import { desksApi } from '../api/api';

interface DeskCardProps {
  desk: Desk;
  isAdmin: boolean;
  selectedDate: string;
  workStart: string;
  workEnd: string;
  equipment: Equipment[];
  onBookSuccess: () => void;
  onDeleteSuccess: () => void;
  onEdit?: (desk: Desk) => void;
  isEditing?: boolean;
}

const TIME_SLOTS: string[] = [];
for (let h = 8; h < 20; h++) {
  TIME_SLOTS.push(`${h.toString().padStart(2, '0')}:00`);
  TIME_SLOTS.push(`${h.toString().padStart(2, '0')}:30`);
}
TIME_SLOTS.push('20:00');

const DeskCard: React.FC<DeskCardProps> = ({ 
  desk, 
  isAdmin, 
  selectedDate, 
  workStart, 
  workEnd,
  equipment,
  onBookSuccess, 
  onDeleteSuccess,
  onEdit,
  isEditing
}) => {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [showModal, setShowModal] = useState(false);
  const [isAllDay, setIsAllDay] = useState(true);
  const [startTime, setStartTime] = useState(workStart);
  const [endTime, setEndTime] = useState(workEnd);
  const [selectedEquipment, setSelectedEquipment] = useState<{id: number, qty: number}[]>([]);
  
  const availableTimes = new Set<string>();
  if (desk.availableSlots) {
    desk.availableSlots.forEach(slot => {
      let current = slot.start;
      while (current < slot.end) {
        availableTimes.add(current);
        const [h, m] = current.split(':').map(Number);
        const nextM = m + 30;
        const nextH = nextM >= 60 ? h + 1 : h;
        const nextMinute = nextM >= 60 ? 0 : nextM;
        current = `${nextH.toString().padStart(2, '0')}:${nextMinute.toString().padStart(2, '0')}`;
      }
    });
  }
  
  const filteredTimeSlots = TIME_SLOTS.filter(t => availableTimes.has(t));
  
  useEffect(() => {
    if (showModal && filteredTimeSlots.length > 0) {
      const firstSlot = filteredTimeSlots[0];
      const lastSlot = filteredTimeSlots[filteredTimeSlots.length - 1];
      setStartTime(firstSlot);
      setEndTime(lastSlot);
    }
  }, [showModal, filteredTimeSlots.length]);

  const handleBook = async () => {
    if (!selectedDate) {
      setError('Select date');
      return;
    }
    
    if (!isAllDay && (!startTime || !endTime)) {
      setError('Select time');
      return;
    }
    
    if (!hasAvailableSlots) {
      setError('No available time slots');
      return;
    }

    setLoading(true);
    setError('');
    
    try {
      let bookStartTime = isAllDay && desk.availableSlots && desk.availableSlots.length > 0 
        ? desk.availableSlots[0].start 
        : (isAllDay ? workStart : startTime);
      let bookEndTime = isAllDay && desk.availableSlots && desk.availableSlots.length > 0 
        ? desk.availableSlots[desk.availableSlots.length - 1].end 
        : (isAllDay ? workEnd : endTime);
      
      const request: BookingRequest = {
        deskId: desk.id,
        bookingDate: selectedDate,
        startTime: bookStartTime,
        endTime: bookEndTime,
        isAllDay,
        equipment: selectedEquipment.map(e => ({ equipmentId: e.id, quantity: e.qty }))
      };
      await desksApi.book(desk.id, request);
      onBookSuccess();
      setShowModal(false);
      setSelectedEquipment([]);
    } catch (err: any) {
      setError(err.response?.data?.message || 'Booking failed');
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async () => {
    if (!confirm('Delete this desk?')) return;
    
    try {
      await desksApi.delete(desk.id);
      onDeleteSuccess();
    } catch (err: any) {
      setError(err.response?.data?.message || 'Delete failed');
    }
  };

  const toggleEquipment = (eqId: number) => {
    setSelectedEquipment(prev => {
      const exists = prev.find(e => e.id === eqId);
      if (exists) {
        return prev.filter(e => e.id !== eqId);
      }
      return [...prev, { id: eqId, qty: 1 }];
    });
  };

  const handleCardClick = () => {
    if (isAdmin && onEdit) {
      onEdit(desk);
    }
  };

  const hasAvailableSlots = desk.availableSlots && desk.availableSlots.length > 0;
  const isAvailable = hasAvailableSlots;

  return (
    <>
      <div 
        onClick={handleCardClick}
        className={`bg-white/10 backdrop-blur-sm border-2 rounded-2xl p-5 transition-all duration-300 flex flex-col ${
          isEditing 
            ? 'border-purple-500 ring-2 ring-purple-500/50 scale-[1.02]' 
            : !isAvailable 
              ? 'border-red-500/30' 
              : desk.isBooked 
                ? 'border-yellow-500/30' 
                : 'border-green-500/30 hover:border-green-500/50'
        } ${isAdmin && onEdit ? 'cursor-pointer hover:scale-[1.02] hover:shadow-xl' : 'hover:scale-[1.02] hover:shadow-xl'}`}
      >
        <div className="flex justify-between items-start mb-3">
          <h3 className="text-xl font-bold text-white">Стол #{desk.number}</h3>
          <span className={`px-3 py-1 rounded-full text-xs font-medium ${
            desk.isBooked && !desk.isBookedPartially 
              ? 'bg-red-500/20 text-red-300' 
              : desk.isBookedPartially 
                ? 'bg-yellow-500/20 text-yellow-300'
                : 'bg-green-500/20 text-green-300'
          }`}>
            {desk.isBooked && !desk.isBookedPartially ? 'Занят' : desk.isBookedPartially ? 'Частично' : 'Свободен'}
          </span>
        </div>
        
        <div className="space-y-2 mb-4 flex-grow">
          <div className="flex flex-wrap gap-2">
            {desk.hasMonitor && (
              <span className="bg-blue-500/20 text-blue-300 text-xs px-2 py-1 rounded-full">
                {desk.monitorSize}" ({desk.monitorCount}x)
              </span>
            )}
            {desk.hasHeadphones && (
              <span className="bg-purple-500/20 text-purple-300 text-xs px-2 py-1 rounded-full">
                Наушники
              </span>
            )}
            {desk.hasStandingDesk && (
              <span className="bg-orange-500/20 text-orange-300 text-xs px-2 py-1 rounded-full">
                Стоячий
              </span>
            )}
          </div>
          
          {desk.availableSlots && desk.availableSlots.length > 0 && !desk.isBooked && (
            <div className="text-xs text-gray-400">
              <p className="font-medium">Свободные слоты:</p>
              {desk.availableSlots.slice(0, 3).map((slot, i) => (
                <span key={i} className="text-green-400 mr-2">{slot.start}-{slot.end}</span>
              ))}
              {desk.availableSlots.length > 3 && <span className="text-gray-500">+{desk.availableSlots.length - 3} ещё</span>}
            </div>
          )}
          
          {desk.availableSlots && desk.availableSlots.length > 0 && desk.isBookedPartially && (
            <div className="text-xs text-gray-400">
              <p className="font-medium">Свободные слоты:</p>
              {desk.availableSlots.slice(0, 3).map((slot, i) => (
                <span key={i} className="text-green-400 mr-2">{slot.start}-{slot.end}</span>
              ))}
              {desk.availableSlots.length > 3 && <span className="text-gray-500">+{desk.availableSlots.length - 3} ещё</span>}
            </div>
          )}
          
          {desk.notes && (
            <p className="text-gray-400 text-sm">{desk.notes}</p>
          )}
        </div>
        
        {error && <p className="text-red-400 text-sm mb-3">{error}</p>}
        
        <div className="mt-auto">
          <div className="flex gap-2">
            {isAvailable && !isAdmin && (
              <button
                onClick={() => setShowModal(true)}
                className="flex-1 bg-gradient-to-r from-green-600 to-emerald-600 text-white py-2 px-4 rounded-lg hover:from-green-500 hover:to-emerald-500 disabled:opacity-50 disabled:cursor-not-allowed transition-all duration-300 font-medium"
              >
                Забронировать
              </button>
            )}
            
            {isAdmin && (
              <button
                onClick={(e) => {
                  e.stopPropagation();
                  handleDelete();
                }}
                className="flex-1 bg-red-500/20 text-red-300 py-2 px-4 rounded-lg hover:bg-red-500/30 transition-all duration-300 font-medium"
              >
                Delete
              </button>
            )}
          </div>
        </div>
      </div>

      {showModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4">
          <div className="bg-slate-800 border border-white/10 rounded-2xl p-6 max-w-md w-full max-h-[90vh] overflow-y-auto">
            <h3 className="text-xl font-bold text-white mb-4">Бронирование стола #{desk.number}</h3>
            
            <div className="mb-4">
              <label className="flex items-center gap-2 text-white cursor-pointer">
                <input
                  type="checkbox"
                  checked={isAllDay}
                  onChange={(e) => setIsAllDay(e.target.checked)}
                  className="w-4 h-4"
                />
                Весь день {desk.availableSlots && desk.availableSlots.length > 0 
                  ? `(${desk.availableSlots[0].start} - ${desk.availableSlots[desk.availableSlots.length - 1].end})`
                  : `(${workStart} - ${workEnd})`}
              </label>
            </div>

            {!isAllDay && (
              <div className="grid grid-cols-2 gap-4 mb-4">
                <div>
                  <label htmlFor="start-time" className="block text-gray-400 text-sm mb-1">Начало</label>
                  <select
                    id="start-time"
                    value={startTime}
                    onChange={(e) => setStartTime(e.target.value)}
                    className="w-full px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white"
                  >
                    {filteredTimeSlots.filter(t => t < endTime).map(t => (
                      <option key={t} value={t} className="bg-slate-700">{t}</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label htmlFor="end-time" className="block text-gray-400 text-sm mb-1">Конец</label>
                  <select
                    id="end-time"
                    value={endTime}
                    onChange={(e) => setEndTime(e.target.value)}
                    className="w-full px-3 py-2 bg-slate-700 border border-white/20 rounded-lg text-white"
                  >
                    {filteredTimeSlots.filter(t => t > startTime).map(t => (
                      <option key={t} value={t} className="bg-slate-700">{t}</option>
                    ))}
                  </select>
                </div>
              </div>
            )}

            {equipment && equipment.length > 0 && (
              <div className="mb-4">
                <label className="block text-gray-400 text-sm mb-2">Дополнительное оборудование</label>
                <div className="space-y-2">
                  {equipment.map(eq => (
                    <label key={eq.id} className="flex items-center justify-between bg-white/5 p-2 rounded-lg cursor-pointer hover:bg-white/10">
                      <span className="text-white text-sm">{eq.name}</span>
                      <div className="flex items-center gap-2">
                        <span className="text-gray-400 text-xs">Доступно: {eq.availableQuantity}</span>
                        <input
                          type="checkbox"
                          checked={selectedEquipment.some(e => e.id === eq.id)}
                          onChange={() => toggleEquipment(eq.id)}
                          disabled={eq.availableQuantity === 0}
                          className="w-4 h-4"
                        />
                      </div>
                    </label>
                  ))}
                </div>
              </div>
            )}

            {error && <p className="text-red-400 text-sm mb-4">{error}</p>}

            <div className="flex gap-3">
              <button
                onClick={handleBook}
                disabled={loading}
                className="flex-1 bg-green-600 text-white py-2 px-4 rounded-lg hover:bg-green-500 disabled:opacity-50 transition-colors"
              >
                {loading ? 'Бронирование...' : 'Подтвердить'}
              </button>
              <button
                onClick={() => {
                  setShowModal(false);
                  setSelectedEquipment([]);
                  setError('');
                }}
                className="flex-1 bg-gray-600 text-white py-2 px-4 rounded-lg hover:bg-gray-500 transition-colors"
              >
                Отмена
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
};

export default DeskCard;
