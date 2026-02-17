import { useAuth } from '../contexts/AuthContext';

export function Dashboard() {
  const { user, logout } = useAuth();

  const handleLogout = async () => {
    try {
      await logout();
    } catch (err) {
      console.error('Logout error:', err);
    }
  };

  return (
    <div style={styles.container}>
      <div style={styles.card}>
        <h1 style={styles.title}>Dashboard</h1>
        
        {user && (
          <div style={styles.userInfo}>
            <div style={styles.infoRow}>
              <strong>Email:</strong> {user.email}
            </div>
            <div style={styles.infoRow}>
              <strong>User ID:</strong> {user.id}
            </div>
            <div style={styles.infoRow}>
              <strong>Roles:</strong> {user.roles.join(', ')}
            </div>
            {user.firstName && (
              <div style={styles.infoRow}>
                <strong>Name:</strong> {user.firstName} {user.lastName}
              </div>
            )}
          </div>
        )}

        <button onClick={handleLogout} style={styles.button}>
          Logout
        </button>
      </div>
    </div>
  );
}

const styles = {
  container: {
    maxWidth: '800px',
    margin: '50px auto',
    padding: '20px',
  },
  card: {
    backgroundColor: '#fff',
    padding: '40px',
    borderRadius: '8px',
    boxShadow: '0 2px 10px rgba(0,0,0,0.1)',
  },
  title: {
    marginBottom: '30px',
  },
  userInfo: {
    marginBottom: '30px',
    padding: '20px',
    backgroundColor: '#f8f9fa',
    borderRadius: '4px',
  },
  infoRow: {
    marginBottom: '12px',
    fontSize: '16px',
  },
  button: {
    padding: '12px 24px',
    fontSize: '16px',
    backgroundColor: '#dc3545',
    color: 'white',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
  },
};