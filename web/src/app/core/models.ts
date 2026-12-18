export type Role = 'Admin' | 'Vendedor' | 'Contador';
export type TipoComprobante = 'Factura' | 'Boleta';

export interface Session {
  token: string;
  nombreCompleto: string;
  role: Role;
  empresa: string;
}

export interface Product {
  id: string;
  codigo: string;
  descripcion: string;
  valorUnitario: number;
  precioConIgv: number;
  stock: number;
}

export interface Customer {
  id: string;
  tipoDocumento: 'DNI' | 'RUC';
  numeroDocumento: string;
  razonSocial: string;
  email: string | null;
}

export interface InvoiceSummary {
  id: string;
  tipo: TipoComprobante;
  numero: string;
  fechaEmision: string;
  cliente: string;
  documentoCliente: string;
  total: number;
  estado: 'Emitido' | 'Anulado';
}

export interface InvoiceItem {
  codigo: string;
  descripcion: string;
  cantidad: number;
  valorUnitario: number;
  valorVenta: number;
  igv: number;
  precioVenta: number;
}

export interface InvoiceDetail extends InvoiceSummary {
  operacionGravada: number;
  igv: number;
  motivoAnulacion: string | null;
  items: InvoiceItem[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface SalesSummary {
  ventasMes: number;
  igvMes: number;
  comprobantesMes: number;
  ticketPromedio: number;
  productosStockBajo: number;
  ventasUltimos30Dias: { fecha: string; total: number }[];
  topProductos: { codigo: string; descripcion: string; unidades: number; ventas: number }[];
}

/** Respuesta de error RFC 7807 que devuelve la API. */
export interface ProblemDetails {
  title: string;
  status: number;
  detail?: string;
  errors?: Record<string, string[]>;
}
