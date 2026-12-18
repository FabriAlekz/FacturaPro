namespace FacturaPro.Domain.Enums;

public enum UserRole { Admin = 1, Vendedor = 2, Contador = 3 }

/// <summary>Catálogo 06 SUNAT: tipo de documento de identidad.</summary>
public enum TipoDocumentoIdentidad { DNI = 1, RUC = 6 }

/// <summary>Catálogo 01 SUNAT: tipo de comprobante.</summary>
public enum TipoComprobante { Factura = 1, Boleta = 3 }

public enum EstadoComprobante { Emitido = 1, Anulado = 2 }
