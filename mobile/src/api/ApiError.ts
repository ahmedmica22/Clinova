// status 0 means the server could not be reached.
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
  }

  // The server answers with ProblemDetails, validation errors or a list of account errors.
  static async from(response: Response): Promise<ApiError> {
    const body = await response.json().catch(() => null);
    const validation = body?.errors ? Object.values(body.errors).flat() : [];
    const messages = Array.isArray(body) ? body : validation;
    return new ApiError(response.status, body?.detail ?? messages.join("\n"));
  }
}
