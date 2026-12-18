// Guion del video de FacturaPro. Coordenadas en píxeles de las capturas (1440×860).
const tag = (n) => `<span class="t">&lt;${n}&gt;</span>`;
const end = (n) => `<span class="t">&lt;/${n}&gt;</span>`;
const v = (x) => `<span class="v">${x}</span>`;
window.FILM = {
  title: 'Factura<span>Pro</span>',
  tagline: 'Ventas y facturación electrónica para varias empresas',
  accent: '#60a5fa', glow1: 'rgba(59,130,246,.35)', glow2: 'rgba(30,77,140,.5)', grid: 'rgba(96,165,250,.16)',
  cover: ['fp-invoices', 'fp-dashboard', 'fp-new'],
  ring: ['fp-dashboard', 'fp-invoices', 'fp-new', 'fp-products', 'fp-invoice-detail', 'fp-login'],
  badges: ['.NET 8', 'Clean Architecture + CQRS', 'SQL Server + RLS', 'Angular', 'SUNAT UBL 2.1', 'xUnit'],
  scenes: [
    {
      img: 'fp-login', url: 'localhost:4200/login',
      title: 'Cada empresa entra a su propio espacio',
      text: 'El token JWT lleva la empresa del usuario y SQL Server filtra cada consulta con Row-Level Security.',
      cursor: { from: [1000, 700], to: [720, 477], t0: 1.1, t1: 2.2 },
    },
    {
      img: 'fp-dashboard', url: 'localhost:4200/dashboard',
      title: 'Las ventas del mes, de un vistazo',
      text: 'Ventas, IGV, ticket promedio y productos más vendidos, calculados por la API.',
      focus: { x: 262, y: 101, w: 1146, h: 86, zoom: 1.6, t0: 1.6, label: 'Solo cuenta los comprobantes de esta empresa' },
    },
    {
      img: 'fp-new', url: 'localhost:4200/comprobantes/nuevo',
      title: 'Nueva venta con el IGV calculado al instante',
      text: 'Cliente con RUC: factura F001. Con DNI: boleta B001. El stock se descuenta al emitir.',
      cursor: { from: [700, 600], to: [1258, 298], t0: .9, t1: 1.8 },
      focus: { x: 1109, y: 102, w: 298, h: 235, zoom: 2.1, t0: 2.0, label: 'Op. gravada + IGV 18 % = total' },
    },
    {
      img: 'fp-invoice-detail', url: 'localhost:4200/comprobantes',
      title: 'Factura emitida y su XML para SUNAT',
      text: 'Cada comprobante genera su XML en formato UBL 2.1.',
      cursor: { from: [700, 520], to: [1218, 498], t0: .9, t1: 1.9 },
      extra: 'xml',
      xml: [
        `<span class="h">&lt;?xml version="1.0" encoding="UTF-8"?&gt;</span>`,
        tag('Invoice'),
        `  ${tag('cbc:UBLVersionID')}${v('2.1')}${end('cbc:UBLVersionID')}`,
        `  ${tag('cbc:ID')}${v('F001-00000044')}${end('cbc:ID')}`,
        `  ${tag('cbc:IssueDate')}${v('2026-12-17')}${end('cbc:IssueDate')}`,
        `  <span class="t">&lt;cbc:InvoiceTypeCode</span> <span class="a">listID</span>=${v('"0101"')}<span class="t">&gt;</span>${v('01')}${end('cbc:InvoiceTypeCode')}`,
        `  ${tag('cac:TaxTotal')}`,
        `    <span class="t">&lt;cbc:TaxAmount</span> <span class="a">currencyID</span>=${v('"PEN"')}<span class="t">&gt;</span>${v('187.20')}${end('cbc:TaxAmount')}`,
        `  ${end('cac:TaxTotal')}`,
        `  ${tag('cac:LegalMonetaryTotal')}`,
        `    <span class="t">&lt;cbc:PayableAmount</span> <span class="a">currencyID</span>=${v('"PEN"')}<span class="t">&gt;</span>${v('1227.20')}${end('cbc:PayableAmount')}`,
        `  ${end('cac:LegalMonetaryTotal')}`,
        end('Invoice'),
      ].join('\n'),
    },
  ],
};
