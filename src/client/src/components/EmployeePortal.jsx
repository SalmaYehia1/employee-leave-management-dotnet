import React, { useEffect, useState } from 'react';
import API from '../services/api';

export default function EmployeePortal({ onLogout }) {
  const [profile, setProfile] = useState(null);
  const [company, setCompany] = useState(null);
  const [loading, setLoading] = useState(true);
  
  // Vacation Request form states
  const [vacationTypes, setVacationTypes] = useState([]);
  const [vacationForm, setVacationForm] = useState({ vacationTypeId: '', startDate: '', endDate: '' });
  const [message, setMessage] = useState('');

  useEffect(() => {
    const employeeId = localStorage.getItem('employeeId');

    Promise.all([
      employeeId ? API.get(`/employee/${employeeId}`).catch(() => ({ data: null })) : Promise.resolve({ data: null }),
      API.get('/companies/me').catch(() => ({ data: null })),
      API.get('/vacationrequest/types').catch(() => ({ data: [] }))
    ]).then(([profileRes, companyRes, typesRes]) => {
      setProfile(profileRes.data);
      setCompany(companyRes.data);
      setVacationTypes(typesRes.data);
      setLoading(false);
    });
  }, []);

  const handleRequestVacation = async (e) => {
    e.preventDefault();
    setMessage('');
    const employeeId = localStorage.getItem('employeeId');

    try {
      // Calls POST /api/vacationrequest[cite: 5]
      await API.post('/vacationrequest', {
        employeeId: parseInt(employeeId),
        vacationTypeId: parseInt(vacationForm.vacationTypeId),
        startDate: vacationForm.startDate,
        endDate: vacationForm.endDate
      });
      setMessage('✅ Vacation request submitted successfully!');
      setVacationForm({ vacationTypeId: '', startDate: '', endDate: '' });
      
      // Refresh profile to update balances
      const res = await API.get(`/employee/${employeeId}`);
      if (res.data) setProfile(res.data);
    } catch (err) {
      const errText = typeof err.response?.data === 'string' ? err.response.data : '❌ Request failed.';
      setMessage(errText);
    }
  };

  if (loading) return <div style={{ padding: '2rem' }}>Loading portal...</div>;

  const balances = profile?.balances || profile?.Balances || [];

  return (
    <div style={{ padding: '2.5rem', maxWidth: '1000px', margin: 'auto', fontFamily: 'sans-serif', background: '#f8f9fa', minHeight: '100vh' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '2rem', background: '#fff', padding: '1.5rem 2rem', borderRadius: '12px' }}>
        <div>
          <h1 style={{ margin: 0 }}>Employee Portal</h1>
          <p style={{ margin: '4px 0 0 0', color: '#666' }}>{company?.name || 'Company Portal'}</p>
        </div>
        <button onClick={onLogout} style={{ padding: '0.6rem 1.2rem', background: '#dc3545', color: '#fff', border: 'none', borderRadius: '6px', cursor: 'pointer', fontWeight: 'bold' }}>Logout</button>
      </div>

      {profile && (
        <div style={{ background: '#fff', padding: '2rem', borderRadius: '12px', marginBottom: '2rem' }}>
          <h2>Welcome, {profile.firstName} {profile.lastName}</h2>
          <p><strong>Email:</strong> {profile.email}</p>
          <p><strong>Birthdate:</strong> {new Date(profile.birthdate).toLocaleDateString()}</p>
        </div>
      )}

      <div style={{ background: '#eef2f7', padding: '2rem', borderRadius: '12px', marginBottom: '2rem' }}>
        <h3>📊 Your Vacation Balances</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', gap: '1rem', marginTop: '1rem' }}>
          {balances.map((b, idx) => {
            const total = b.balance ?? b.Balance ?? 0;
            const used = b.used ?? b.Used ?? 0;
            const typeName = b.vacationTypeName || vacationTypes.find(vt => vt.id === b.vacationTypeId)?.name || `Type #${b.vacationTypeId}`;
            return (
              <div key={idx} style={{ background: '#fff', padding: '1rem', borderRadius: '6px', boxShadow: '0 1px 3px rgba(0,0,0,0.05)' }}>
                <h4 style={{ margin: '0 0 6px 0', color: '#0d6efd' }}>{typeName}</h4>
                <p style={{ margin: '2px 0', fontSize: '0.9rem' }}>Total: {total}</p>
                <p style={{ margin: '2px 0', fontSize: '0.9rem' }}>Used: {used}</p>
                <p style={{ margin: '2px 0', fontSize: '0.9rem', color: '#198754' }}>Remaining: {total - used}</p>
              </div>
            );
          })}
        </div>
      </div>

      <div style={{ background: '#fff', padding: '2rem', borderRadius: '12px' }}>
        <h3>Submit Vacation Request</h3>
        {message && <div style={{ padding: '10px', background: message.includes('✅') ? '#d1e7dd' : '#f8d7da', color: message.includes('✅') ? '#0f5132' : '#842029', borderRadius: '6px', marginBottom: '1rem' }}>{message}</div>}
        <form onSubmit={handleRequestVacation}>
          <div style={{ marginBottom: '1rem' }}>
            <label style={{ fontSize: '0.85rem', fontWeight: 'bold' }}>Vacation Type</label>
            <select value={vacationForm.vacationTypeId} onChange={(e) => setVacationForm({...vacationForm, vacationTypeId: e.target.value})} style={inputStyle} required>
              <option value="">Select Type</option>
              {vacationTypes.map(vt => <option key={vt.id} value={vt.id}>{vt.name}</option>)}
            </select>
          </div>
          <div style={{ marginBottom: '1rem' }}>
            <label style={{ fontSize: '0.85rem', fontWeight: 'bold' }}>Start Date</label>
            <input type="date" value={vacationForm.startDate} onChange={(e) => setVacationForm({...vacationForm, startDate: e.target.value})} style={inputStyle} required />
          </div>
          <div style={{ marginBottom: '1rem' }}>
            <label style={{ fontSize: '0.85rem', fontWeight: 'bold' }}>End Date</label>
            <input type="date" value={vacationForm.endDate} onChange={(e) => setVacationForm({...vacationForm, endDate: e.target.value})} style={inputStyle} required />
          </div>
          <button type="submit" style={{ padding: '10px 20px', background: '#0d6efd', color: '#fff', border: 'none', borderRadius: '6px', cursor: 'pointer', fontWeight: 'bold' }}>Submit Request</button>
        </form>
      </div>
    </div>
  );
}

const inputStyle = { width: '100%', padding: '10px', borderRadius: '6px', border: '1px solid #ced4da', boxSizing: 'border-box', marginTop: '4px' };
