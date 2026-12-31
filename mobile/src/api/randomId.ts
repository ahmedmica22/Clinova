// Unique enough to tell one device or one attempt from another; not a secret.
export const randomId = () => `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`;
