namespace Dact.Domain;

public enum UserRole { Reporter = 0, Staff = 1, Dispatcher = 2, Admin = 3 }

public enum DepartmentType { Electric, Water, Furniture, Sanitation, Security, Building, IT }
public enum IncidentCategory { WaterLeak, Electrical, Furniture, Sanitation, DoorLock, WallCeiling, FireSmoke, Other }

public enum IncidentSeverity { Low = 0, Medium = 1, High = 2, Critical = 3 }

public enum IncidentStatus { New, Classified, Assigned, InProgress, WaitingConfirmation, Closed, Reopened }