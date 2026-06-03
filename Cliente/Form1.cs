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
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Cliente
{
    public partial class FrmValidador : Form
    {
        private TcpClient remoto;
        private NetworkStream flujo;

        public FrmValidador()
        {
            InitializeComponent();
        }

        private void FrmValidador_Load(object sender, EventArgs e)
        {
            try
            {
                // Nos conectamos al servidor en el puerto 8080
                remoto = new TcpClient("127.0.0.1", 8080);
                flujo = remoto.GetStream();
            }
            catch (SocketException ex)
            {
                MessageBox.Show("No se pudo establecer conexión " + ex.Message, "ERROR");
            }
            finally
            {
                // Si falla la conexión, nos aseguramos de no dejar el socket abierto
                if (flujo == null) remoto?.Close();
            }

            panPlaca.Enabled = false;
            chkLunes.Enabled = false;
            chkMartes.Enabled = false;
            chkMiercoles.Enabled = false;
            chkJueves.Enabled = false;
            chkViernes.Enabled = false;
            chkDomingo.Enabled = false;
            chkSabado.Enabled = false;
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            string usuario = txtUsuario.Text;
            string contraseña = txtPassword.Text;
            if (usuario == "" || contraseña == "")
            {
                MessageBox.Show("Se requiere el ingreso de usuario y contraseña", "ADVERTENCIA");
                return;
            }

            Pedido pedido = new Pedido
            {
                Comando = "INGRESO",
                Parametros = new[] { usuario, contraseña }
            };

            // --- MODIFICACIÓN DE LA PRÁCTICA 07 ---
            // Creamos un objeto de nuestra nueva clase Protocolo y llamamos a HazOperacion desde ahí.
            // Le pasamos el pedido y el flujo (stream) para que se encargue de mandarlo.
            Protocolos.Protocolo miProtocolo = new Protocolos.Protocolo();
            Respuesta respuesta = miProtocolo.HazOperacion(pedido, flujo);

            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error de red", "ERROR");
                return;
            }

            if (respuesta.Estado == "OK" && respuesta.Mensaje == "ACCESO_CONCEDIDO")
            {
                panPlaca.Enabled = true;
                panLogin.Enabled = false;
                MessageBox.Show("Acceso concedido", "INFORMACIÓN");
                txtModelo.Focus();
            }
            else if (respuesta.Estado == "NOK" && respuesta.Mensaje == "ACCESO_NEGADO")
            {
                panPlaca.Enabled = false;
                panLogin.Enabled = true;
                MessageBox.Show("No se pudo ingresar, revise credenciales", "ERROR");
                txtUsuario.Focus();
            }
        }

        private void btnConsultar_Click(object sender, EventArgs e)
        {
            string modelo = txtModelo.Text;
            string marca = txtMarca.Text;
            string placa = txtPlaca.Text;

            Pedido pedido = new Pedido
            {
                Comando = "CALCULO",
                Parametros = new[] { modelo, marca, placa }
            };

            // Volvemos a usar la clase Protocolo aquí también
            Protocolos.Protocolo miProtocolo = new Protocolos.Protocolo();
            Respuesta respuesta = miProtocolo.HazOperacion(pedido, flujo);

            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error de red", "ERROR");
                return;
            }

            if (respuesta.Estado == "NOK")
            {
                MessageBox.Show("Error en la solicitud.", "ERROR");
                DesmarcarDias();
            }
            else
            {
                var partes = respuesta.Mensaje.Split(' ');
                MessageBox.Show("Se recibió: " + respuesta.Mensaje, "INFORMACIÓN");
                byte resultado = Byte.Parse(partes[1]);

                DesmarcarDias();

                switch (resultado)
                {
                    case 0b00100000: chkLunes.Checked = true; break;
                    case 0b00010000: chkMartes.Checked = true; break;
                    case 0b00001000: chkMiercoles.Checked = true; break;
                    case 0b00000100: chkJueves.Checked = true; break;
                    case 0b00000010: chkViernes.Checked = true; break;
                }
            }
        }

        private void btnNumConsultas_Click(object sender, EventArgs e)
        {
            Pedido pedido = new Pedido
            {
                Comando = "CONTADOR",
                Parametros = new[] { "hola" }
            };

            // Y una vez más, usamos la clase Protocolo en vez de hacerlo a mano
            Protocolos.Protocolo miProtocolo = new Protocolos.Protocolo();
            Respuesta respuesta = miProtocolo.HazOperacion(pedido, flujo);

            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error de red", "ERROR");
                return;
            }

            if (respuesta.Estado == "NOK")
            {
                MessageBox.Show("Error en la solicitud.", "ERROR");
            }
            else
            {
                var partes = respuesta.Mensaje.Split(' ');
                MessageBox.Show("El número de pedidos recibidos en este cliente es " + partes[0], "INFORMACIÓN");
            }
        }

        private void DesmarcarDias()
        {
            chkLunes.Checked = false;
            chkMartes.Checked = false;
            chkMiercoles.Checked = false;
            chkJueves.Checked = false;
            chkViernes.Checked = false;
        }

        private void FrmValidador_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (flujo != null) flujo.Close();
            if (remoto != null && remoto.Connected) remoto.Close();
        }

        private void panPlaca_Paint(object sender, PaintEventArgs e)
        {

        }

        // NOTA: Borré el método local private Respuesta HazOperacion(Pedido pedido) 
        // que estaba aquí al final porque el profe pidió que esa lógica se vaya al archivo del Protocolo.
    }
}