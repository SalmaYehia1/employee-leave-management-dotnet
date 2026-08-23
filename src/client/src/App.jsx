import React, { useState, useEffect } from 'react';
import Login from './components/Login';
import AdminDashboard from './components/AdminDashboard';
import EmployeePortal from './components/EmployeePortal';

export default function App() {
  const [role, setRole] = useState(null);

  useEffect(() => {
    const savedRole = localStorage.getItem('userRole');
    if (savedRole) setRole(savedRole);
  }, []);

  if (!role) {
    return <Login onLoginSuccess={(assignedRole) => setRole(assignedRole)} />;
  }

  return (
    <div>
      <button onClick={() => { localStorage.clear(); setRole(null); }} style={{ float: 'right', margin: '1rem' }}>
        Logout
      </button>
      {role === 'Admin' ? <AdminDashboard /> : <EmployeePortal />}
    </div>
  );
}
