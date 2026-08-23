import React, { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import API from '../services/api';

const ALL_DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

export default function AdminDashboard({ onLogout }) {
  const [activeTab, setActiveTab] = useState('employees');
  const [employees, setEmployees] = useState([]);
  const [searchQuery, setSearchQuery] = useState('');
  const [selectedEmployee, setSelectedEmployee] = useState(null);
  
  const [editForm, setEditForm] = useState({ firstName: '', middleName: '', lastName: '', email: '', birthdate: '' });
  const [vacationForm, setVacationForm] = useState({ vacationTypeId: '', startDate: '', endDate: '' });
  const [vacationTypes, setVacationTypes] = useState([]);
  const [employeeBalances, setEmployeeBalances] = useState([]);
  const [employeeRequests, setEmployeeRequests] = useState([]);
  const [employeeMessage, setEmployeeMessage] = useState('');

  const [companyDetails, setCompanyDetails] = useState(null);
  const [weekendDays, setWeekendDays] = useState([]);
  const [settingsMessage, setSettingsMessage] = useState('');

  const todayStr = new Date().toISOString().split('T')[0];

  useEffect(() => {
    fetchEmployees('');
    fetchSettings();

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(API.defaults.baseURL ? API.defaults.baseURL.replace('/api', '/vacationHub') : 'http://localhost:5000/vacationHub', {
        accessTokenFactory: () => localStorage.getItem('token')
      })
      .withAutomaticReconnect()
      .build();

    connection.start().catch(err => console.error('SignalR Connection Error: ', err));

    connection.on('EmployeeCreated', () => fetchEmployees(searchQuery));
    connection.on('EmployeeUpdated', (data) => {
      fetchEmployees(searchQuery);
      if (selectedEmployee && selectedEmployee.id === data.employeeId) {
        setSelectedEmployee(prev => ({ ...prev, ...data }));
      }
    });

    connection.on('BalanceUpdated', (data) => {
      if (selectedEmployee && selectedEmployee.id === data.employeeId) {
        API.get(`/employee/${selectedEmployee.id}`).then(res => {
          if (res.data) {
            setEmployeeBalances(res.data.vacationBalances || res.data.VacationBalances || []);
            setEmployeeRequests(res.data.vacationRequests || res.data.VacationRequests || []);
          }
        }).catch(() => {});
      }
    });

    return () => connection.stop();
  }, [selectedEmployee, searchQuery]);

  const fetchEmployees = (query) => {
    const url = query ? `/employee?searchTerm=${encodeURIComponent(query)}` : '/employee';
    API.get(url)
      .then(res => setEmployees(res.data))
      .catch(err => console.error("Error fetching employees:", err));
  };

  const handleSearchChange = (e) => {
    const val = e.target.value;
    setSearchQuery(val);
    fetchEmployees(val);
  };

  const fetchSettings = () => {
    API.get('/companies/me').then(res => setCompanyDetails(res.data)).catch(() => {});
    API.get('/vacationrequest/types').then(res => setVacationTypes(res.data)).catch(() => {});
    API.get('/settings/weekend-days').then(res => {
      const days = res.data.map(d => typeof d === 'string' ? d : (d.dayName || ''));
      setWeekendDays(days);
    }).catch(() => {});
  };

  const handleToggleWeekendDay = async (day) => {
    setSettingsMessage('');
    let updated;
    if (weekendDays.includes(day)) {
      updated = weekendDays.filter(d => d !== day);
    } else {
      updated = [...weekendDays, day];
    }

    try {
      await API.post('/settings/weekend-days', updated);
      setWeekendDays(updated);
      setSettingsMessage('✅ Weekend days updated successfully!');
      setTimeout(() => setSettingsMessage(''), 3000);
    } catch {
      setSettingsMessage('❌ Failed to update weekend days.');
    }
  };

  const handleSelectEmployee = async (emp) => {
    setSelectedEmployee(emp);
    setEditForm({
      id: emp.id,
      firstName: emp.firstName || '',
      middleName: emp.middleName || '',
      lastName: emp.lastName || '',
      email: emp.email || '',
      birthdate: emp.birthdate ? emp.birthdate.split('T')[0] : '',
      genderTypeId: emp.genderTypeId || 1,
      rowVersion: emp.rowVersion || ''
    });
    setEmployeeMessage('');

    try {
      const res = await API.get(`/employee/${emp.id}`);
      if (res.data) {
        setEmployeeBalances(res.data.vacationBalances || res.data.VacationBalances || res.data.balances || []);
        setEmployeeRequests(res.data.vacationRequests || res.data.VacationRequests || []);
      }
    } catch {
      setEmployeeBalances([]);
      setEmployeeRequests([]);
    }
  };

  const handleUpdateEmployee = async (e) => {
    e.preventDefault();
    try {
      await API.put(`/employee/${editForm.id}`, {
        ...editForm,
        balanceIds: employeeBalances.map(b => b.id || 0),
        balances: employeeBalances.map(b => b.balance || b.Balance || 21),
        useds: employeeBalances.map(b => b.used || b.Used || 0),
        rowVersions: employeeBalances.map(b => b.rowVersion || "")
      });
      setEmployeeMessage('✅ Employee updated successfully!');
      fetchEmployees(searchQuery);
    } catch (err) {
      setEmployeeMessage('❌ ' + (err.response?.data?.message || 'Failed to update employee.'));
    }
  };

  const handleRequestVacation = async (e) => {
    e.preventDefault();
    setEmployeeMessage('');
    try {
      await API.post('/vacationrequest', {
        employeeId: selectedEmployee.id,
        vacationTypeId: parseInt(vacationForm.vacationTypeId),
        startDate: vacationForm.startDate,
        endDate: vacationForm.endDate
      });
      
      setEmployeeMessage('✅ Vacation request submitted successfully!');
      setVacationForm({ vacationTypeId: '', startDate: '', endDate: '' });
      
      const res = await API.get(`/employee/${selectedEmployee.id}`);
      if (res.data) {
        setEmployeeBalances(res.data.vacationBalances || res.data.VacationBalances || res.data.balances || []);
        setEmployeeRequests(res.data.vacationRequests || res.data.VacationRequests || []);
      }
    } catch (err) {
      const errorMsg = typeof err.response?.data === 'string' ? err.response.data : '❌ Request failed.';
      setEmployeeMessage(errorMsg);
    }
  };

  return (
    <div style={{ padding: '2.5rem', maxWidth: '1280px', margin: 'auto', fontFamily: "'Inter', system-ui, sans-serif", background: '#f4f6f9', minHeight: '100vh', color: '#333' }}>
      
      {/* Top Header Card */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '2rem', background: '#ffffff', padding: '1.5rem 2.5rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
        <div>
          <h1 style={{ margin: 0, fontSize: '1.75rem', fontWeight: '800', color: '#1e293b' }}>HR / Admin Dashboard</h1>
          <p style={{ margin: '4px 0 0 0', color: '#64748b', fontWeight: '500' }}>🏢 {companyDetails?.name || 'Loading Company...'}</p>
        </div>
        <button onClick={onLogout} style={{ padding: '0.65rem 1.4rem', background: '#ef4444', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600', transition: 'background 0.2s' }}>Logout</button>
      </div>

      {/* Tabs Switcher */}
      <div style={{ display: 'flex', gap: '1rem', marginBottom: '2rem' }}>
        <button onClick={() => { setActiveTab('employees'); setSelectedEmployee(null); }} style={tabStyle(activeTab === 'employees')}>👥 Employees Directory</button>
        <button onClick={() => setActiveTab('settings')} style={tabStyle(activeTab === 'settings')}>⚙️ Company & Settings</button>
      </div>

      {/* TAB 1: EMPLOYEES DIRECTORY */}
      {activeTab === 'employees' && !selectedEmployee && (
        <div style={{ background: '#ffffff', padding: '2rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
          <input 
            type="text" 
            placeholder="🔍 Search employees by name or email..." 
            value={searchQuery}
            onChange={handleSearchChange}
            style={{ width: '100%', padding: '14px 18px', borderRadius: '10px', border: '1px solid #e2e8f0', marginBottom: '1.5rem', boxSizing: 'border-box', fontSize: '0.95rem', outline: 'none', background: '#f8fafc' }}
          />

          <div style={{ overflowX: 'auto' }}>
            <table style={{ width: '100%', borderCollapse: 'collapse' }}>
              <thead>
                <tr style={{ background: '#f8fafc', textAlign: 'left', borderBottom: '2px solid #e2e8f0' }}>
                  <th style={{ padding: '14px 16px', color: '#475569', fontWeight: '600' }}>Name</th>
                  <th style={{ padding: '14px 16px', color: '#475569', fontWeight: '600' }}>Email</th>
                  <th style={{ padding: '14px 16px', textAlign: 'right', color: '#475569', fontWeight: '600' }}>Actions</th>
                </tr>
              </thead>
              <tbody>
                {employees.map(emp => (
                  <tr key={emp.id} style={{ borderBottom: '1px solid #f1f5f9', transition: 'background 0.15s' }}>
                    <td style={{ padding: '16px', fontWeight: '600', color: '#1e293b' }}>{emp.firstName} {emp.lastName}</td>
                    <td style={{ padding: '16px', color: '#64748b' }}>{emp.email}</td>
                    <td style={{ padding: '16px', textAlign: 'right' }}>
                      <button onClick={() => handleSelectEmployee(emp)} style={{ padding: '8px 16px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600', boxShadow: '0 2px 4px rgba(37,99,235,0.2)' }}>Manage Profile</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* MANAGING SPECIFIC EMPLOYEE PROFILE */}
      {activeTab === 'employees' && selectedEmployee && (
        <div style={{ background: '#ffffff', padding: '2.5rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
          <button onClick={() => setSelectedEmployee(null)} style={{ marginBottom: '1.5rem', padding: '8px 16px', background: '#f1f5f9', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600', color: '#475569' }}>&larr; Back to Directory</button>
          
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: '1.5rem' }}>
            <h2 style={{ margin: 0, color: '#1e293b', fontSize: '1.5rem' }}>Managing: {selectedEmployee.firstName} {selectedEmployee.lastName}</h2>
          </div>
          
          {employeeMessage && <div style={{ padding: '12px 16px', background: employeeMessage.includes('✅') ? '#dcfce7' : '#fee2e2', color: employeeMessage.includes('✅') ? '#166534' : '#991b1b', borderRadius: '8px', marginBottom: '1.5rem', fontWeight: '600' }}>{employeeMessage}</div>}

          {/* Vacation Balances Cards */}
          <div style={{ background: '#f8fafc', padding: '1.5rem', borderRadius: '12px', marginBottom: '2rem', border: '1px solid #e2e8f0' }}>
            <h3 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.1rem', marginBottom: '1rem' }}>📊 Vacation Balances</h3>
            {employeeBalances.length === 0 ? (
              <p style={{ color: '#64748b', margin: 0 }}>No balance records found.</p>
            ) : (
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(220px, 1fr))', gap: '1rem' }}>
                {employeeBalances.map((bal, idx) => {
                  const total = bal.balance ?? bal.Balance ?? 0;
                  const used = bal.used ?? bal.Used ?? 0;
                  const typeName = bal.vacationType?.name || bal.VacationTypeName || vacationTypes.find(vt => vt.id === bal.vacationTypeId)?.name || `Type #${bal.vacationTypeId}`;
                  return (
                    <div key={idx} style={{ background: '#fff', padding: '1.25rem', borderRadius: '10px', boxShadow: '0 2px 8px rgba(0,0,0,0.04)', border: '1px solid #e2e8f0' }}>
                      <h4 style={{ margin: '0 0 8px 0', color: '#2563eb', fontSize: '1.05rem' }}>{typeName}</h4>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.9rem', color: '#64748b', marginBottom: '4px' }}>
                        <span>Total Allowance:</span>
                        <strong style={{ color: '#1e293b' }}>{total}</strong>
                      </div>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.9rem', color: '#64748b', marginBottom: '4px' }}>
                        <span>Used Days:</span>
                        <strong style={{ color: '#dc2626' }}>{used}</strong>
                      </div>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.95rem', fontWeight: '700', color: '#16a34a', marginTop: '8px', paddingTop: '6px', borderTop: '1px dashed #e2e8f0' }}>
                        <span>Remaining:</span>
                        <span>{total - used}</span>
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </div>

          {/* Vacation History Table */}
          <div style={{ background: '#ffffff', padding: '1.5rem', borderRadius: '12px', marginBottom: '2rem', border: '1px solid #e2e8f0' }}>
            <h3 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.1rem' }}>📋 Vacation History & Requests</h3>
            <div style={{ overflowX: 'auto', marginTop: '1rem' }}>
              <table style={{ width: '100%', borderCollapse: 'collapse', background: '#fff', borderRadius: '8px', overflow: 'hidden' }}>
                <thead>
                  <tr style={{ background: '#f8fafc', textAlign: 'left', fontSize: '0.85rem', color: '#475569', borderBottom: '2px solid #e2e8f0' }}>
                    <th style={{ padding: '12px' }}>Vacation Type</th>
                    <th style={{ padding: '12px' }}>From Date</th>
                    <th style={{ padding: '12px' }}>To Date</th>
                    <th style={{ padding: '12px' }}>Days Count</th>
                    <th style={{ padding: '12px' }}>Requested At</th>
                    <th style={{ padding: '12px' }}>Status</th>
                  </tr>
                </thead>
                <tbody>
                  {employeeRequests.length === 0 ? (
                    <tr>
                      <td colSpan="6" style={{ padding: '20px', textAlign: 'center', color: '#94a3b8', fontSize: '0.9rem' }}>
                        No vacation requests found for this employee yet.
                      </td>
                    </tr>
                  ) : (
                    employeeRequests.map((req, idx) => {
                      const reqTypeName = req.vacationType?.name || req.VacationTypeName || vacationTypes.find(vt => vt.id === req.vacationTypeId)?.name || 'Standard';
                      const startDate = req.startDate ? new Date(req.startDate) : null;
                      const endDate = req.endDate ? new Date(req.endDate) : null;
                      const requestedAt = req.createdAt || req.CreatedAt || req.requestedAt || new Date();
                      
                      let daysCount = '-';
                      if (startDate && endDate) {
                        const diffTime = Math.abs(endDate - startDate);
                        daysCount = Math.ceil(diffTime / (1000 * 60 * 60 * 24)) + 1;
                      }

                      return (
                        <tr key={idx} style={{ borderBottom: '1px solid #f1f5f9', fontSize: '0.9rem' }}>
                          <td style={{ padding: '12px', fontWeight: '600', color: '#2563eb' }}>{reqTypeName}</td>
                          <td style={{ padding: '12px', color: '#334155' }}>{startDate ? startDate.toLocaleDateString() : ''}</td>
                          <td style={{ padding: '12px', color: '#334155' }}>{endDate ? endDate.toLocaleDateString() : ''}</td>
                          <td style={{ padding: '12px', fontWeight: '700', color: '#1e293b' }}>{daysCount} days</td>
                          <td style={{ padding: '12px', color: '#64748b' }}>{new Date(requestedAt).toLocaleDateString()}</td>
                          <td style={{ padding: '12px', color: '#16a34a', fontWeight: '600' }}>Submitted</td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
          </div>

          {/* Edit Details & Request Vacation Forms Grid */}
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '2rem' }}>
            <div style={{ background: '#f8fafc', padding: '1.75rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
              <h3 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.1rem' }}>✏️ Edit Profile Details</h3>
              <form onSubmit={handleUpdateEmployee}>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>First Name</label>
                  <input type="text" value={editForm.firstName} onChange={(e) => setEditForm({...editForm, firstName: e.target.value})} style={inputStyle} required />
                </div>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Last Name</label>
                  <input type="text" value={editForm.lastName} onChange={(e) => setEditForm({...editForm, lastName: e.target.value})} style={inputStyle} required />
                </div>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Email</label>
                  <input type="email" value={editForm.email} onChange={(e) => setEditForm({...editForm, email: e.target.value})} style={inputStyle} required />
                </div>
                <div style={{ marginBottom: '1.25rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Birthdate</label>
                  <input type="date" value={editForm.birthdate} onChange={(e) => setEditForm({...editForm, birthdate: e.target.value})} style={inputStyle} required />
                </div>
                <button type="submit" style={{ padding: '10px 18px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Save Changes</button>
              </form>
            </div>

            <div style={{ background: '#f8fafc', padding: '1.75rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
              <h3 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.1rem' }}>🏖️ Request Vacation</h3>
              <form onSubmit={handleRequestVacation}>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Vacation Type</label>
                  <select value={vacationForm.vacationTypeId} onChange={(e) => setVacationForm({...vacationForm, vacationTypeId: e.target.value})} style={inputStyle} required>
                    <option value="">Select Type</option>
                    {vacationTypes.map(vt => <option key={vt.id} value={vt.id}>{vt.name}</option>)}
                  </select>
                </div>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Start Date</label>
                  <input type="date" min={todayStr} value={vacationForm.startDate} onChange={(e) => setVacationForm({...vacationForm, startDate: e.target.value})} style={inputStyle} required />
                </div>
                <div style={{ marginBottom: '1.25rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>End Date</label>
                  <input type="date" min={vacationForm.startDate || todayStr} value={vacationForm.endDate} onChange={(e) => setVacationForm({...vacationForm, endDate: e.target.value})} style={inputStyle} required />
                </div>
                <button type="submit" style={{ padding: '10px 18px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Submit Request</button>
              </form>
            </div>
          </div>
        </div>
      )}

      {/* TAB 2: COMPANY & SETTINGS */}
      {activeTab === 'settings' && (
        <div style={{ background: '#ffffff', padding: '2.5rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
          <h2 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.5rem', marginBottom: '0.5rem' }}>Company Settings</h2>
          <p style={{ color: '#64748b', fontSize: '1.05rem', marginBottom: '2rem' }}>Configure rules and overview for <strong>{companyDetails?.name || 'Company'}</strong></p>
          
          <h3 style={{ fontSize: '1.1rem', color: '#1e293b', marginBottom: '1rem' }}>📦 Configured Vacation Types</h3>
          <div style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap', marginBottom: '2.5rem' }}>
            {vacationTypes.map(vt => (
              <div key={vt.id} style={{ background: '#f8fafc', padding: '1rem 1.25rem', borderRadius: '10px', border: '1px solid #e2e8f0', minWidth: '180px' }}>
                <h4 style={{ margin: '0 0 4px 0', color: '#2563eb' }}>{vt.name}</h4>
                <p style={{ margin: 0, fontSize: '0.85rem', color: '#64748b' }}>Default Allowance: <strong>{vt.defaultAllowance} days</strong></p>
              </div>
            ))}
          </div>

          <h3 style={{ fontSize: '1.1rem', color: '#1e293b', marginBottom: '0.5rem' }}>📅 Manage Company Weekend Days</h3>
          <p style={{ color: '#64748b', fontSize: '0.9rem', marginBottom: '1rem' }}>Select the days of the week that act as weekends for your company. Changes are saved automatically upon selection.</p>
          
          {settingsMessage && <div style={{ padding: '12px 16px', background: settingsMessage.includes('✅') ? '#dcfce7' : '#fee2e2', color: settingsMessage.includes('✅') ? '#166534' : '#991b1b', borderRadius: '8px', marginBottom: '1.5rem', fontWeight: '600' }}>{settingsMessage}</div>}
          
          {/* Interactive Day Selection Checkboxes/Pills */}
          <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
            {ALL_DAYS.map((day) => {
              const isSelected = weekendDays.includes(day);
              return (
                <button
                  key={day}
                  type="button"
                  onClick={() => handleToggleWeekendDay(day)}
                  style={{
                    padding: '12px 20px',
                    borderRadius: '10px',
                    border: isSelected ? '2px solid #2563eb' : '1px solid #cbd5e1',
                    background: isSelected ? '#eff6ff' : '#ffffff',
                    color: isSelected ? '#1d4ed8' : '#475569',
                    fontWeight: isSelected ? '700' : '500',
                    cursor: 'pointer',
                    boxShadow: isSelected ? '0 2px 6px rgba(37,99,235,0.15)' : 'none',
                    transition: 'all 0.15s ease'
                  }}
                >
                  {isSelected ? `✓ ${day}` : day}
                </button>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

const tabStyle = (active) => ({
  background: active ? '#2563eb' : '#ffffff',
  color: active ? '#ffffff' : '#475569',
  border: active ? 'none' : '1px solid #e2e8f0',
  padding: '12px 24px',
  borderRadius: '10px',
  cursor: 'pointer',
  fontWeight: '700',
  boxShadow: active ? '0 4px 12px rgba(37,99,235,0.2)' : '0 2px 4px rgba(0,0,0,0.02)',
  transition: 'all 0.15s ease'
});

const inputStyle = { width: '100%', padding: '12px 14px', borderRadius: '8px', border: '1px solid #cbd5e1', boxSizing: 'border-box', fontSize: '0.95rem', outline: 'none', background: '#ffffff' };
