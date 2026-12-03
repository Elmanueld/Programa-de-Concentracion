using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Net;
using System.Linq;
using CapaDatos;

namespace CapaNegocio
{
    public class N_VerificacionCorreo
    {
        private readonly N_Usuario usuarios = new N_Usuario();
        public bool RestauracionCuentaPendiente { get; private set; }

        public bool EstaConfigurado()
        {
            return ClienteApiVerificacion.EstaConfigurado();
        }

        public Exception SolicitarCodigo(string correo)
        {
            bool hayRegistroLocal = false;
            int? idRegistroLocal = null;

            try
            {
                RestauracionCuentaPendiente = false;
                correo = (correo ?? "").Trim();
                N_Usuario.ValidarCorreo(correo);
                hayRegistroLocal = usuarios.HayRegistroPendiente(correo);
                idRegistroLocal = usuarios.PrepararRegistroRemoto(correo);
                ClienteApiVerificacion.SolicitarCodigo(correo);
                if (idRegistroLocal.HasValue)
                    usuarios.CompletarRegistroRemoto(idRegistroLocal.Value);
                return null;
            }
            catch (ApiVerificacionException ex) when (hayRegistroLocal && ex.StatusCode == HttpStatusCode.Conflict)
            {
                RestauracionCuentaPendiente = true;
                try
                {
                    if (usuarios.SolicitarRestauracionRemota(correo)) return null;
                    RestauracionCuentaPendiente = false;
                    return ex;
                }
                catch (ApiVerificacionException errorRestauracion)
                {
                    if (errorRestauracion.StatusCode == HttpStatusCode.Conflict)
                        RestauracionCuentaPendiente = false;
                    return errorRestauracion;
                }
                catch (Exception errorRestauracion)
                {
                    return errorRestauracion;
                }
            }
            catch (HttpRequestException ex)
            {
                return ErrorConexionPendiente(hayRegistroLocal, ex);
            }
            catch (ApiVerificacionException ex)
            {
                if (hayRegistroLocal && ((int)ex.StatusCode == 429 || (int)ex.StatusCode >= 500))
                    return new RegistroRemotoPendienteException("El registro local sigue pendiente. " + ex.Message, ex);
                if (hayRegistroLocal)
                    return new InvalidOperationException("El registro local sigue pendiente. " + ex.Message, ex);
                return ex;
            }
            catch (TaskCanceledException ex)
            {
                return ErrorConexionPendiente(hayRegistroLocal, ex);
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        public Exception ConfirmarCodigo(string correo, string codigo)
        {
            try
            {
                correo = (correo ?? "").Trim();
                N_Usuario.ValidarCorreo(correo);
                codigo = (codigo ?? "").Trim();
                if (codigo.Length != 6)
                    return new ArgumentException("Introduzca el código de seis dígitos.");
                foreach (char digito in codigo)
                    if (digito < '0' || digito > '9')
                        return new ArgumentException("El código debe contener solo números.");

                if (RestauracionCuentaPendiente)
                {
                    usuarios.ConfirmarRestauracionRemota(correo, codigo);
                    RestauracionCuentaPendiente = false;
                }
                else
                {
                    ClienteApiVerificacion.ConfirmarCodigo(correo, codigo);
                }
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        public Exception ConfirmarCambioCorreo(string correo, string codigo)
        {
            try
            {
                correo = (correo ?? "").Trim();
                N_Usuario.ValidarCorreo(correo);
                codigo = (codigo ?? "").Trim();
                if (codigo.Length != 6 || codigo.Any(digito => digito < '0' || digito > '9'))
                    return new ArgumentException("Introduzca el código numérico de seis dígitos.");
                ClienteApiVerificacion.ConfirmarCambioCorreo(correo, codigo);
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        private static Exception ErrorConexionPendiente(bool hayRegistroLocal, Exception causa)
        {
            if (hayRegistroLocal)
                return new RegistroRemotoPendienteException(
                    "El registro quedó guardado en SQLite y pendiente de conexión.", causa);
            return new InvalidOperationException(
                "No se pudo conectar con el servicio de verificación. Comprueba Internet e inténtalo de nuevo.", causa);
        }

    }

    public sealed class RegistroRemotoPendienteException : InvalidOperationException
    {
        public RegistroRemotoPendienteException(string mensaje, Exception causa) : base(mensaje, causa) { }
    }
}
