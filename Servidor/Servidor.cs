// =================================================================
// Escuela Politécnica Nacional
// Facultad de Ingeniería Eléctrica y Electrónica
// Nombre: Oscar Ortega
// Materia: Aplicaciones Distribuidas
// Grupo: GR2B_07
// Fecha de Entrega: 03/06/2026
// Práctica: Práctica 07 - Gestión de Versiones e Integración Continua
// =================================================================

using Protocolos;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Servidor
{
    class Servidor
    {
        private static TcpListener escuchador;
        // Diccionario para guardar las IPs de los clientes y cuántas consultas hacen
        private static Dictionary<string, int> listadoClientes
            = new Dictionary<string, int>();

        static void Main(string[] args)
        {
            try
            {
                escuchador = new TcpListener(IPAddress.Any, 8080);
                escuchador.Start();
                Console.WriteLine("Servidor inició en el puerto 8080..."); //en realidad es el pierto 8080 por lo que lo cambié también

                while (true)
                {
                    TcpClient cliente = escuchador.AcceptTcpClient();
                    Console.WriteLine("Cliente conectado, puerto: {0}", cliente.Client.RemoteEndPoint.ToString());

                    // Creamos un hilo por cada cliente para que el servidor no se trabe si entran varios a la vez
                    Thread hiloCliente = new Thread(ManipuladorCliente);
                    hiloCliente.Start(cliente);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al iniciar el servidor: " +
                    ex.Message);
            }
            finally
            {
                escuchador?.Stop();
            }
        }

        private static void ManipuladorCliente(object obj)
        {
            TcpClient cliente = (TcpClient)obj;
            NetworkStream flujo = null;
            try
            {
                flujo = cliente.GetStream();
                byte[] bufferTx;
                byte[] bufferRx = new byte[1024];
                int bytesRx;

                while ((bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length)) > 0)
                {
                    string mensajeRx =
                        Encoding.UTF8.GetString(bufferRx, 0, bytesRx);
                    Console.WriteLine("Se recibio: " + mensajeRx);

                    string direccionCliente =
                        cliente.Client.RemoteEndPoint.ToString();


                    // Aquí ya no usamos Pedido y Respuesta directamente. 
                    // Creamos la clase Protocolo y dejamos que ella resuelva todo.
                    // Le pasamos el diccionario 'listadoClientes' para arreglar el bug de situacion de carrera
                    Protocolos.Protocolo miProtocolo = new Protocolos.Protocolo();
                    Respuesta respuesta = miProtocolo.ResolverPedido(mensajeRx, direccionCliente, listadoClientes);

                    Console.WriteLine("Se envió: " + respuesta.ToString());

                    // Transformamos la respuesta a bytes para mandarla por la red
                    bufferTx = Encoding.UTF8.GetBytes(respuesta.ToString());
                    flujo.Write(bufferTx, 0, bufferTx.Length);
                }

            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al manejar el cliente: " + ex.Message);
            }
            finally
            {
                flujo?.Close();
                cliente?.Close();
            }
        }

        // Los métodos ResolverPedido, ValidarPlaca, ObtenerIndicadorDia y ContadorCliente 
        // los borré de aquí porque el profe pidió que todo eso vaya en la nueva clase Protocolo.
    }
}