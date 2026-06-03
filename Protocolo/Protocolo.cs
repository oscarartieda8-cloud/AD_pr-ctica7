// =================================================================
// Escuela Politécnica Nacional
// Facultad de Ingeniería Eléctrica y Electrónica
// Nombre: Oscar Ortega
// Materia: Aplicaciones Distribuidas
// Grupo: GR2B_07
// Fecha de Entrega: 03/06/2026
// Práctica: Práctica 07 - Gestión de Versiones e Integración Continua
// =================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Protocolos
{

    // Es la Clase que se encarga de empaquetar los comandos enviados
    public class Pedido
    {
        public string Comando { get; set; }
        public string[] Parametros { get; set; }

        public static Pedido Procesar(string mensaje)
        {
            var partes = mensaje.Split(' ');
            return new Pedido
            {
                Comando = partes[0].ToUpper(),
                Parametros = partes.Skip(1).ToArray()
            };
        }

        public override string ToString()
        {
            return $"{Comando} {string.Join(" ", Parametros)}";
        }
    }

    //Es la clase que se encarga de manejar las respuestas del servidor (OK / NOK)
    public class Respuesta
    {
        public string Estado { get; set; }
        public string Mensaje { get; set; }

        public override string ToString()
        {
            return $"{Estado} {Mensaje}";
        }
    }


    public class Protocolo
    {
        // Método que antes estaba en Form1.cs del Cliente
        // Envía un pedido al servidor y espera la respuesta
        public Respuesta HazOperacion(Pedido pedido, NetworkStream flujo)
        {
            if (flujo != null)
            {
                // Convertimos el pedido a bytes y lo mandamos por el cable
                byte[] bufferTx = Encoding.UTF8.GetBytes(pedido.ToString());
                flujo.Write(bufferTx, 0, bufferTx.Length);

                // Esperamos y leemos lo que el servidor nos responda
                byte[] bufferRx = new byte[1024];
                int bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length);
                string mensajeRx = Encoding.UTF8.GetString(bufferRx, 0, bytesRx);

                // Desarmamos la respuesta del servidor en Estado y Mensaje
                var partes = mensajeRx.Split(' ');
                return new Respuesta
                {
                    Estado = partes[0],
                    Mensaje = string.Join(" ", partes.Skip(1).ToArray())
                };
            }
            return null;
        }

        // Método que antes estaba en Servidor.cs
        //Recibe los mensajes del cliente y decide qué hacer
        public Respuesta ResolverPedido(string mensajeRx, string direccionCliente, Dictionary<string, int> listadoClientes)
        {
            Pedido pedido = Pedido.Procesar(mensajeRx);
            Respuesta respuesta = new Respuesta { Estado = "NOK", Mensaje = "Comando no reconocido" };

            switch (pedido.Comando)
            {
                case "INGRESO":
                    // Validación de usuario root y contraseña
                    if (pedido.Parametros.Length == 2 && pedido.Parametros[0] == "root" && pedido.Parametros[1] == "admin20")
                    {
                        respuesta = new Random().Next(2) == 0
                            ? new Respuesta { Estado = "OK", Mensaje = "ACCESO_CONCEDIDO" }
                            : new Respuesta { Estado = "NOK", Mensaje = "ACCESO_NEGADO" };
                    }
                    else { respuesta.Mensaje = "ACCESO_NEGADO"; }
                    break;

                case "CALCULO":
                    if (pedido.Parametros.Length == 3)
                    {
                        string placa = pedido.Parametros[2];
                        if (ValidarPlaca(placa))
                        {
                            byte indicadorDia = ObtenerIndicadorDia(placa);
                            respuesta = new Respuesta { Estado = "OK", Mensaje = $"{placa} {indicadorDia}" };

                            // SOLUCCIÓN AL BUG: Usamos lock para evitar problemas si varios hilos tocan el diccionario a la vez
                            lock (listadoClientes)
                            {
                                if (listadoClientes.ContainsKey(direccionCliente))
                                    listadoClientes[direccionCliente]++;
                                else
                                    listadoClientes[direccionCliente] = 1;
                            }
                        }
                        else { respuesta.Mensaje = "Placa no válida"; }
                    }
                    break;

                case "CONTADOR":
                    // Lectura segura del contador de consultas usando lock
                    lock (listadoClientes)
                    {
                        if (listadoClientes.ContainsKey(direccionCliente))
                            respuesta = new Respuesta { Estado = "OK", Mensaje = listadoClientes[direccionCliente].ToString() };
                        else
                            respuesta.Mensaje = "No hay solicitudes previas";
                    }
                    break;
            }
            return respuesta;
        }

        // Valida que la placa tenga el formato ecuatoriano de 3 letras y 4 números
        private bool ValidarPlaca(string placa)
        {
            return Regex.IsMatch(placa, @"^[A-Z]{3}[0-9]{4}$");
        }

        // Retorna el byte correspondiente según el último dígito de la placa para el Pico y Placa
        private byte ObtenerIndicadorDia(string placa)
        {
            int ultimoDigito = int.Parse(placa.Substring(6, 1));
            switch (ultimoDigito)
            {
                case 1: case 2: return 0b00100000; // Lunes
                case 3: case 4: return 0b00010000; // Martes
                case 5: case 6: return 0b00001000; // Miércoles
                case 7: case 8: return 0b00000100; // Jueves
                case 9: case 0: return 0b00000010; // Viernes
                default: return 0;
            }
        }
    }
}