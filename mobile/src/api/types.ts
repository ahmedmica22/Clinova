// Mirrors the server's DTOs. Enums travel as numbers.
export const BookingType = { FixedTimeSlot: 1, Queue: 2 } as const;
export const AppointmentType = { NewConsultation: 1, FollowUp: 2 } as const;
export const AppointmentStatus = {
  Confirmed: 1,
  CheckedIn: 2,
  InConsultation: 3,
  Completed: 4,
  Cancelled: 5,
  NoShow: 6,
} as const;
export const TransactionStatus = { Pending: 1, Succeeded: 2, Failed: 3 } as const;
export const Gender = { Female: 1, Male: 2, PreferNotToSay: 3 } as const;
export const DevicePlatform = { Android: 1, IOS: 2 } as const;
export const LiveTopic = { Appointment: 1, Payment: 2, Availability: 3, Notification: 4 } as const;

export interface PatientSession {
  accessToken: string;
  refreshToken: string;
}

export interface AccountProfile {
  firstName: string;
  lastName: string;
  email: string | null;
}

export interface Option {
  id: number;
  name: string;
}

export interface Page<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface Doctor {
  id: number;
  name: string;
  specialty: string;
  clinic: string;
  governorate: string;
  area: string;
  biography: string | null;
  qualifications: string;
  yearsOfExperience: number;
  consultationFee: number;
  followUpFee: number;
  rating: number | null;
  nextAvailableDate: string | null;
}

export interface PublicReview {
  rating: number;
  comment: string | null;
  createdAt: string;
}

export interface Slot {
  id: number;
  start: string;
  end: string;
  available: boolean;
}

export interface Session {
  id: number;
  date: string;
  start: string;
  end: string;
  type: number;
  capacity: number | null;
  slots: Slot[];
}

export interface Appointment {
  id: number;
  doctorId: number;
  doctor: string;
  clinic: string;
  date: string;
  start: string;
  bookingType: number;
  type: number;
  queueNumber: number | null;
  status: number;
  fee: number;
  isPaid: boolean;
  isReviewed: boolean;
}

export interface QueuePlace {
  queueNumber: number;
  ahead: number;
}

export interface Payment {
  id: number;
  appointmentId: number;
  amount: number;
  method: number;
  status: number;
  isSimulated: boolean;
  createdAt: string;
}

export interface PrescriptionItem {
  medicationName: string;
  dosage: string;
  frequency: string;
  duration: string;
  instructions: string | null;
}

export interface Prescription {
  id: number;
  generalInstructions: string | null;
  items: PrescriptionItem[];
}

export interface MedicalRecord {
  id: number;
  doctor: string;
  visitDate: string;
  symptoms: string;
  diagnosis: string;
  clinicalNotes: string | null;
  treatmentPlan: string | null;
  followUpRecommendations: string | null;
  patientSummary: string | null;
  prescriptions: Prescription[];
}

export interface Notification {
  id: number;
  appointmentId: number | null;
  type: number;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationPage extends Page<Notification> {
  unread: number;
}

export const SenderType = { Patient: 1, Assistant: 2 } as const;

export interface Conversation {
  id: number;
  title: string;
  updatedAt: string;
}

export interface ChatMessage {
  id: number;
  sender: number;
  content: string;
}

export interface AssistantReply {
  conversationId: number;
  question: ChatMessage;
  answer: ChatMessage;
  doctors: Doctor[];
}
