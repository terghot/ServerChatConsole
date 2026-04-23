using System.Diagnostics.Contracts;
using System.Net;
using System.Net.Sockets;

Server server1 = new Server();
await server1.ListenAsync();
class Server
{
    public TcpListener listener = new TcpListener(IPAddress.Any, 8888);
    public List<Client> clients = new List<Client>();
    public async Task ListenAsync()
    {
        try
        {
            listener.Start();
            while (true)
            {
                TcpClient clientAccept = await listener.AcceptTcpClientAsync();                
                Client client1 = new Client(clientAccept, this);
                clients.Add(client1);
                Task.Run(() => client1.Process());
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            Disconnect();
        }
    }

    public async Task WriteAll(string id, string message)
    {
        foreach(var client in clients)
        {          
               await client.Writer.WriteLineAsync(message);
               await client.Writer.FlushAsync();            
        }
    }

    public async Task Disconnect()
    {
        foreach(var client in clients)
        {
            client.Dispose();
        }
        listener.Stop();
    }

    public async Task RemoveId(string id)
    {
        var clientDel = clients.FirstOrDefault(c => c.Id == id);
        clients.Remove(clientDel);
        clientDel.Dispose();
    }
}

class Client
{
    public string Id { get; } = Guid.NewGuid().ToString();
    public string UserName { get;private set; }
    public StreamWriter Writer {  get; set; }
    public StreamReader Reader { get; set; }
    TcpClient client;
    Server Server;

    public Client(TcpClient Client, Server server)
    {
        client = Client;
        Server = server;
        var person = client.GetStream();
        Writer = new StreamWriter(person);
        Reader = new StreamReader(person);
    }

    public async Task Process()
    {
        try
        {
            UserName = await Reader.ReadLineAsync();
            string message = $"{UserName} вошел в чат";
            await Server.WriteAll(Id, message);
            Console.WriteLine(message);
            while (true)
            {
                try
                {
                    message = await Reader.ReadLineAsync();
                    if (String.IsNullOrEmpty(message)) 
                        continue;
                    message = $"{UserName}: {message}";
                    await Server.WriteAll(Id, message);
                }
                catch
                {
                    message = $"{UserName} Вышел из чата";
                    Console.WriteLine(message);
                    await Server.WriteAll(Id, message);
                    break;
                }
            }
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            await Server.RemoveId(Id);
        }
    }
    public void Dispose()
    {
        Writer.Close();
        Reader.Close();
        client.Close();
    }
}