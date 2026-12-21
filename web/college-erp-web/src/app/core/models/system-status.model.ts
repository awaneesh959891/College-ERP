export interface ModuleDescriptor {
  key: string;
  name: string;
  version: string;
  schemaName: string;
  description: string;
  isEnabled: boolean;
}

export interface DatabaseStatus {
  isConnected: boolean;
  provider: string;
  latencyMs: number;
  status: string;
}

export interface SystemStatus {
  serviceName: string;
  version: string;
  apiVersion: string;
  environment: string;
  overallStatus: string;
  serverTimeUtc: string;
  uptimeSeconds: number;
  runtimeVersion: string;
  database: DatabaseStatus;
  modules: ModuleDescriptor[];
}

export interface DependencyHealth {
  name: string;
  status: string;
  durationMs: number;
  description?: string | null;
}

export interface SystemHealth {
  overallStatus: string;
  totalDurationMs: number;
  checkedAtUtc: string;
  checks: DependencyHealth[];
}

export interface AuditLog {
  id: string;
  tenantId?: string | null;
  actorId: string;
  action: string;
  entityName: string;
  entityId: string;
  correlationId?: string | null;
  occurredAtUtc: string;
}

export interface ValidationProbeRequest {
  correlationTag: string;
  sampleEmail: string;
  priority: number;
}

export interface ValidationProbeResponse {
  validated: boolean;
  correlationTag: string;
  sampleEmail: string;
  priority: number;
  processedAtUtc: string;
  apiVersion: string;
}
