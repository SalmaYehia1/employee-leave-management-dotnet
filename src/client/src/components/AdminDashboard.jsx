import React, { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import API from '../services/api';

const ALL_DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

export default function AdminDashboard({ onLogout }) {
  const [activeTab, setActiveTab] = useState('employees');
  const [employees, setEmployees] = useState([]);
  const [searchQuery, setSearchQuery] = useState('');
  const [selectedBranchFilter, setSelectedBranchFilter] = useState('');
  const [selectedEmployee, setSelectedEmployee] = useState(null);
  
  // Added profileSummary to the edit form state
  const [editForm, setEditForm] = useState({ firstName: '', middleName: '', lastName: '', email: '', birthdate: '', branchId: '', profileSummary: '' });
  const [vacationForm, setVacationForm] = useState({ vacationTypeId: '', startDate: '', endDate: '' });
  const [vacationTypes, setVacationTypes] = useState([]);
  const [employeeBalances, setEmployeeBalances] = useState([]);
  const [employeeRequests, setEmployeeRequests] = useState([]);
  const [employeeMessage, setEmployeeMessage] = useState('');

  const [companyDetails, setCompanyDetails] = useState(null);
  const [branches, setBranches] = useState([]);
  const [selectedBranchId, setSelectedBranchId] = useState('');
  const [weekendDays, setWeekendDays] = useState([]);
  const [settingsMessage, setSettingsMessage] = useState('');

  const [showAddBranch, setShowAddBranch] = useState(false);
  const [newBranchName, setNewBranchName] = useState('');
  const [newBranchLocation, setNewBranchLocation] = useState('');

  const todayStr = new Date().toISOString().split('T')[0];

  useEffect(() => {
    fetchSettings();
  }, []);

  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl(API.defaults.baseURL ? API.defaults.baseURL.replace('/api', '/vacationHub') : 'http://localhost:5000/vacationHub', {
        accessTokenFactory: () => localStorage.getItem('token')
      })
      .withAutomaticReconnect()
      .build();

    connection.start().catch(err => console.error('SignalR Connection Error: ', err));

    connection.on('EmployeeCreated', () => fetchEmployees(searchQuery, selectedBranchFilter));
    connection.on('EmployeeUpdated', (data) => {
      fetchEmployees(searchQuery, selectedBranchFilter);
      if (selectedEmployee && selectedEmployee.id === (data.employeeId || data.Id)) {
        API.get(`/employee/${selectedEmployee.id}`).then(res => {
          if (res.data) {
            setSelectedEmployee(res.data);
            setEmployeeBalances(res.data.vacationBalances || res.data.VacationBalances || []);
            setEmployeeRequests(res.data.vacationRequests || res.data.VacationRequests || []);
          }
        }).catch(() => {});
      }
    });

    return () => connection.stop();
  }, []);

  useEffect(() => {
    fetchEmployees(searchQuery, selectedBranchFilter);
  }, [selectedEmployee, searchQuery, selectedBranchFilter]);

  const fetchEmployees = async (query, branchId) => {
    try {
      if (query && query.trim().length >= 3) {
        const res = await API.get(`/employee/semantic-search?query=${encodeURIComponent(query)}`);
        let results = res.data;
        if (branchId) {
          const branchName = branches.find(b => b.id === Number(branchId))?.name;
          results = results.filter(emp => emp.branchName === branchName);
        }
        setEmployees(results);
      } else {
        let url = '/employee?';
        const params = [];
        if (query) params.push(`searchTerm=${encodeURIComponent(query)}`);
        if (branchId) params.push(`branchId=${branchId}`);
        
        const res = await API.get(url + params.join('&'));
        setEmployees(res.data);
      }
    } catch (err) {
      console.error("Error fetching/searching employees:", err);
    }
  };

  const handleSearchChange = (e) => {
    setSearchQuery(e.target.value);
  };

  const handleBranchFilterChange = (e) => {
    setSelectedBranchFilter(e.target.value);
  };

  const fetchSettings = () => {
    API.get('/companies/me').then(res => setCompanyDetails(res.data)).catch(() => {});
    API.get('/vacationrequest/types').then(res => setVacationTypes(res.data)).catch(() => {});
    
    API.get('/branches').then(res => {
      setBranches(res.data);
      if (res.data.length > 0) {
        const initialBranchId = selectedBranchId || res.data[0].id;
        setSelectedBranchId(initialBranchId);
        fetchBranchWeekends(initialBranchId);
      }
    }).catch(() => {});
  };

  const fetchBranchWeekends = (branchId) => {
    setSelectedBranchId(branchId);
    API.get(`/settings/weekend-days?branchId=${branchId}`).then(res => {
      const days = res.data.map(d => typeof d === 'string' ? d : (d.dayName || ''));
      setWeekendDays(days);
    }).catch(() => setWeekendDays([]));
  };

  const handleToggleWeekendDay = async (day) => {
    setSettingsMessage('');
    let updated = weekendDays.includes(day)
      ? weekendDays.filter(d => d !== day)
      : [...weekendDays, day];

    try {
      await API.post(`/settings/weekend-days?branchId=${selectedBranchId}`, updated);
      setWeekendDays(updated);
      setSettingsMessage('✅ Weekend days for this branch updated!');
      setTimeout(() => setSettingsMessage(''), 3000);
    } catch {
      setSettingsMessage('❌ Failed to update weekend days.');
    }
  };

  const handleCreateBranch = async (e) => {
    e.preventDefault();
    try {
      await API.post('/branches', {
        name: newBranchName,
        location: newBranchLocation
      });
      setNewBranchName('');
      setNewBranchLocation('');
      setShowAddBranch(false);
      setSettingsMessage('✅ New branch created successfully!');
      fetchSettings();
      setTimeout(() => setSettingsMessage(''), 3000);
    } catch (err) {
      setSettingsMessage('❌ Failed to create branch.');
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
      branchId: emp.branchId || (branches.length > 0 ? branches[0].id : ''),
      profileSummary: emp.profileSummary || emp.ProfileSummary || '',
      genderTypeId: emp.genderTypeId || 1,
      rowVersion: emp.rowVersion || ''
    });
    setEmployeeMessage('');

    try {
      const res = await API.get(`/employee/${emp.id}`);
      const full = res.data;
      if (full) {
        setEmployeeBalances(full.vacationBalances || full.VacationBalances || []);
        setEmployeeRequests(full.vacationRequests || full.VacationRequests || []);
        setEditForm({
          id: full.id ?? full.Id ?? emp.id,
          firstName: full.firstName ?? full.FirstName ?? '',
          middleName: full.middleName ?? full.MiddleName ?? '',
          lastName: full.lastName ?? full.LastName ?? '',
          email: full.email ?? full.Email ?? '',
          birthdate: (full.birthdate ?? full.Birthdate) ? (full.birthdate ?? full.Birthdate).split('T')[0] : '',
          branchId: full.branchId ?? full.BranchId ?? (branches.length > 0 ? branches[0].id : ''),
          profileSummary: full.profileSummary ?? full.ProfileSummary ?? '',
          genderTypeId: full.genderTypeId ?? full.GenderTypeId ?? 1,
          rowVersion: full.rowVersion ?? full.RowVersion ?? ''
        });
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
        branchId: parseInt(editForm.branchId)
      });
      
      setEmployeeMessage('✅ Employee updated successfully!');
      
      setEmployees(prevEmployees => 
        prevEmployees.map(emp => emp.id === editForm.id ? { ...emp, firstName: editForm.firstName, lastName: editForm.lastName, email: editForm.email, branchId: parseInt(editForm.branchId), profileSummary: editForm.profileSummary } : emp)
      );

      fetchEmployees(searchQuery, selectedBranchFilter);
      
      setTimeout(() => {
        setSelectedEmployee(null);
      }, 700);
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
        setEmployeeBalances(res.data.vacationBalances || res.data.VacationBalances || []);
        setEmployeeRequests(res.data.vacationRequests || res.data.VacationRequests || []);
      }
    } catch (err) {
      const errorMsg = typeof err.response?.data === 'string' ? err.response.data : (err.response?.data?.title || 'Request failed.');
      setEmployeeMessage('❌ ' + errorMsg);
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
        <button onClick={onLogout} style={{ padding: '0.65rem 1.4rem', background: '#ef4444', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Logout</button>
      </div>

      {/* Tabs Switcher */}
      <div style={{ display: 'flex', gap: '1rem', marginBottom: '2rem' }}>
        <button onClick={() => { setActiveTab('employees'); setSelectedEmployee(null); }} style={tabStyle(activeTab === 'employees')}>👥 Employees Directory</button>
        <button onClick={() => setActiveTab('settings')} style={tabStyle(activeTab === 'settings')}>⚙️ Company & Branch Settings</button>
      </div>

      {/* TAB 1: EMPLOYEES DIRECTORY */}
      {activeTab === 'employees' && !selectedEmployee && (
        <div style={{ background: '#ffffff', padding: '2rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
          <div style={{ display: 'flex', gap: '1rem', marginBottom: '1.5rem', flexWrap: 'wrap' }}>
            <input 
              type="text" 
              placeholder="🔍 Search name, email, or AI query (e.g., frontend developer)..." 
              value={searchQuery}
              onChange={handleSearchChange}
              style={{ flex: 1, minWidth: '260px', padding: '12px 18px', borderRadius: '10px', border: '1px solid #e2e8f0', fontSize: '0.95rem', outline: 'none', background: '#f8fafc', color: '#1e293b' }}
            />
            <select 
              value={selectedBranchFilter} 
              onChange={handleBranchFilterChange}
              style={{ width: '240px', padding: '12px 14px', borderRadius: '10px', border: '1px solid #e2e8f0', fontSize: '0.95rem', outline: 'none', background: '#ffffff', fontWeight: '500', color: '#334155', cursor: 'pointer' }}
            >
              <option value="">🌐 All Branches</option>
              {branches.map(b => <option key={b.id} value={b.id}>{b.name}</option>)}
            </select>
          </div>

          <div style={{ overflowX: 'auto' }}>
            <table style={{ width: '100%', borderCollapse: 'collapse' }}>
              <thead>
                <tr style={{ background: '#f8fafc', textAlign: 'left', borderBottom: '2px solid #e2e8f0' }}>
                  <th style={{ padding: '14px 16px', color: '#475569', fontWeight: '600', width: '25%' }}>Name</th>
                  <th style={{ padding: '14px 16px', color: '#475569', fontWeight: '600', width: '25%' }}>Email & Branch</th>
                  <th style={{ padding: '14px 16px', color: '#475569', fontWeight: '600', width: '35%' }}>Professional Summary</th>
                  <th style={{ padding: '14px 16px', textAlign: 'right', color: '#475569', fontWeight: '600', width: '15%' }}>Actions</th>
                </tr>
              </thead>
              <tbody>
                {employees.map(emp => {
                  // Handle both standard SQL format and DTO format from Semantic Search
                  const empName = emp.fullName || `${emp.firstName} ${emp.lastName}`;
                  const empBranch = emp.branchName || branches.find(b => b.id === emp.branchId)?.name || 'HQ / General';
                  const empSummary = emp.profileSummary || emp.ProfileSummary || 'No summary provided.';
                  const isSemanticMatch = !!emp.searchContext;

                  return (
                    <tr key={emp.id} style={{ borderBottom: '1px solid #f1f5f9' }}>
                      <td style={{ padding: '16px', fontWeight: '600', color: '#1e293b' }}>
                        {empName}
                        {isSemanticMatch && <span style={{ display: 'block', fontSize: '0.75rem', color: '#10b981', marginTop: '4px' }}>✨ Semantic Match</span>}
                      </td>
                      <td style={{ padding: '16px' }}>
                        <div style={{ color: '#64748b', fontSize: '0.9rem' }}>{emp.email}</div>
                        <div style={{ color: '#2563eb', fontWeight: '500', fontSize: '0.85rem', marginTop: '4px' }}>{empBranch}</div>
                      </td>
                      <td style={{ padding: '16px', color: '#475569', fontSize: '0.9rem', lineHeight: '1.4' }}>
                        {empSummary}
                      </td>
                      <td style={{ padding: '16px', textAlign: 'right' }}>
                        <button onClick={() => handleSelectEmployee(emp)} style={{ padding: '8px 16px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Manage Profile</button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* MANAGING SPECIFIC EMPLOYEE PROFILE */}
      {activeTab === 'employees' && selectedEmployee && (
        <div style={{ background: '#ffffff', padding: '2.5rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
          <button onClick={() => setSelectedEmployee(null)} style={{ marginBottom: '1.5rem', padding: '8px 16px', background: '#f1f5f9', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600', color: '#475569' }}>&larr; Back to Directory</button>
          
          <h2 style={{ margin: '0 0 1.5rem 0', color: '#1e293b', fontSize: '1.5rem' }}>Managing: {editForm.firstName || selectedEmployee.fullName} {editForm.lastName}</h2>
          
          {employeeMessage && <div style={{ padding: '12px 16px', background: employeeMessage.includes('✅') ? '#dcfce7' : '#fee2e2', color: employeeMessage.includes('✅') ? '#166534' : '#991b1b', borderRadius: '8px', marginBottom: '1.5rem', fontWeight: '600' }}>{employeeMessage}</div>}

          {/* Edit Profile & Request Vacation Cards */}
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '2rem', marginBottom: '2rem' }}>
            <div style={{ background: '#f8fafc', padding: '1.75rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
              <h3 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.1rem' }}>✏️ Edit Profile Details</h3>
              <form onSubmit={handleUpdateEmployee}>
                <div style={{ display: 'flex', gap: '1rem', marginBottom: '1rem' }}>
                  <div style={{ flex: 1 }}>
                    <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>First Name</label>
                    <input type="text" value={editForm.firstName} onChange={(e) => setEditForm({...editForm, firstName: e.target.value})} style={inputStyle} required />
                  </div>
                  <div style={{ flex: 1 }}>
                    <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Last Name</label>
                    <input type="text" value={editForm.lastName} onChange={(e) => setEditForm({...editForm, lastName: e.target.value})} style={inputStyle} required />
                  </div>
                </div>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Email</label>
                  <input type="email" value={editForm.email} onChange={(e) => setEditForm({...editForm, email: e.target.value})} style={inputStyle} required />
                </div>
                <div style={{ marginBottom: '1rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Branch Assignment</label>
                  <select value={editForm.branchId} onChange={(e) => setEditForm({...editForm, branchId: e.target.value})} style={inputStyle} required>
                    {branches.map(b => <option key={b.id} value={b.id}>{b.name}</option>)}
                  </select>
                </div>
               {/* Professional Summary (Read-Only) */}
                <div style={{ marginBottom: '1.25rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Professional Summary (Read-Only)</label>
                  <textarea 
                    value={editForm.profileSummary} 
                    readOnly
                    style={{ ...inputStyle, minHeight: '80px', resize: 'vertical', background: '#f1f5f9', color: '#64748b', cursor: 'not-allowed' }} 
                  />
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
                  <input 
                    type="date" 
                    min={todayStr} 
                    value={vacationForm.startDate} 
                    onChange={(e) => setVacationForm({...vacationForm, startDate: e.target.value})} 
                    style={inputStyle} 
                    required 
                  />
                </div>
                <div style={{ marginBottom: '1.25rem' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>End Date</label>
                  <input 
                    type="date" 
                    min={vacationForm.startDate || todayStr} 
                    value={vacationForm.endDate} 
                    onChange={(e) => setVacationForm({...vacationForm, endDate: e.target.value})} 
                    style={inputStyle} 
                    required 
                  />
                </div>
                <button type="submit" style={{ padding: '10px 18px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Submit Request</button>
              </form>
            </div>
          </div>

          {/* Vacation Balances Cards */}
          <div style={{ background: '#f8fafc', padding: '1.5rem', borderRadius: '12px', marginBottom: '2rem', border: '1px solid #e2e8f0' }}>
            <h3 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.1rem', marginBottom: '1rem' }}>📊 Vacation Balances (All Years)</h3>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(220px, 1fr))', gap: '1rem' }}>
              {employeeBalances.map((bal, idx) => {
                const total = bal.balance ?? bal.Balance ?? 0;
                const used = bal.used ?? bal.Used ?? 0;
                const year = bal.year ?? bal.Year ?? 'Current';
                const typeName = bal.vacationType?.name || bal.VacationTypeName || vacationTypes.find(vt => vt.id === bal.vacationTypeId)?.name || `Type #${bal.vacationTypeId}`;
                
                return (
                  <div key={idx} style={{ background: '#fff', padding: '1.25rem', borderRadius: '10px', boxShadow: '0 2px 8px rgba(0,0,0,0.04)', border: '1px solid #e2e8f0', position: 'relative' }}>
                    <span style={{ position: 'absolute', top: '10px', right: '10px', background: '#e0e7ff', color: '#3730a3', fontSize: '0.75rem', fontWeight: '700', padding: '2px 8px', borderRadius: '6px' }}>
                      {year}
                    </span>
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
                    <th style={{ padding: '12px' }}>Working Days (Excl. Weekends)</th>
                    <th style={{ padding: '12px' }}>Total Days (Incl. Weekends)</th>
                    <th style={{ padding: '12px' }}>Requested At</th>
                    <th style={{ padding: '12px' }}>Status</th>
                  </tr>
                </thead>
                <tbody>
                  {employeeRequests.length === 0 ? (
                    <tr>
                      <td colSpan="7" style={{ padding: '20px', textAlign: 'center', color: '#94a3b8', fontSize: '0.9rem' }}>No vacation requests found.</td>
                    </tr>
                  ) : (
                    employeeRequests.map((req, idx) => {
                      const startDate = req.startDate ? new Date(req.startDate) : null;
                      const endDate = req.endDate ? new Date(req.endDate) : null;
                      const requestedAt = req.createdAt || req.CreatedAt || req.requestedAt || new Date();
                      
                      let totalCalendarDays = '-';
                      let workingDays = '-';

                      if (startDate && endDate) {
                        const diffTime = Math.abs(endDate - startDate);
                        totalCalendarDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24)) + 1;
                        
                        workingDays = 0;
                        for (var d = new Date(startDate); d <= endDate; d.setDate(d.getDate() + 1)) {
                          const dayOfWeek = d.getDay();
                          if (dayOfWeek !== 5 && dayOfWeek !== 6) {
                            workingDays++;
                          }
                        }
                      }

                      return (
                        <tr key={idx} style={{ borderBottom: '1px solid #f1f5f9', fontSize: '0.9rem' }}>
                          <td style={{ padding: '12px', fontWeight: '600', color: '#2563eb' }}>{req.vacationType?.name || 'Standard'}</td>
                          <td style={{ padding: '12px', color: '#334155' }}>{startDate ? startDate.toLocaleDateString() : ''}</td>
                          <td style={{ padding: '12px', color: '#334155' }}>{endDate ? endDate.toLocaleDateString() : ''}</td>
                          <td style={{ padding: '12px', fontWeight: '700', color: '#16a34a' }}>{workingDays} days</td>
                          <td style={{ padding: '12px', fontWeight: '600', color: '#64748b' }}>{totalCalendarDays} days</td>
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
        </div>
      )}

      {/* TAB 2: COMPANY & BRANCH SETTINGS */}
      {activeTab === 'settings' && (
        <div style={{ background: '#ffffff', padding: '2.5rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.5rem' }}>
            <div>
              <h2 style={{ margin: 0, color: '#1e293b', fontSize: '1.5rem' }}>Branch Settings</h2>
              <p style={{ margin: '4px 0 0 0', color: '#64748b', fontSize: '1rem' }}>Manage independent branches & weekends for <strong>{companyDetails?.name || 'Company'}</strong></p>
            </div>
            <button 
              onClick={() => setShowAddBranch(true)} 
              style={{ padding: '10px 20px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '700' }}
            >
              ➕ Add New Branch
            </button>
          </div>

          {showAddBranch && (
            <div style={{ background: '#f8fafc', padding: '1.5rem', borderRadius: '12px', border: '1px solid #cbd5e1', marginBottom: '2rem' }}>
              <h3 style={{ marginTop: 0, color: '#1e293b' }}>Create New Branch</h3>
              <form onSubmit={handleCreateBranch} style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap', alignItems: 'flex-end' }}>
                <div style={{ flex: 1, minWidth: '220px' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Branch Name</label>
                  <input type="text" placeholder="e.g. New Cairo Branch" value={newBranchName} onChange={(e) => setNewBranchName(e.target.value)} style={inputStyle} required />
                </div>
                <div style={{ flex: 1, minWidth: '220px' }}>
                  <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Location / City</label>
                  <input type="text" placeholder="e.g. 5th Settlement" value={newBranchLocation} onChange={(e) => setNewBranchLocation(e.target.value)} style={inputStyle} />
                </div>
                <button type="submit" style={{ padding: '12px 20px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Save Branch</button>
                <button type="button" onClick={() => setShowAddBranch(false)} style={{ padding: '12px 16px', background: '#e2e8f0', color: '#475569', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Cancel</button>
              </form>
            </div>
          )}

          <div style={{ marginBottom: '2rem', maxWidth: '400px' }}>
            <label style={{ fontSize: '0.85rem', fontWeight: '600', color: '#475569', display: 'block', marginBottom: '6px' }}>Select Branch to Manage Weekends</label>
            <select 
              value={selectedBranchId} 
              onChange={(e) => fetchBranchWeekends(Number(e.target.value))} 
              style={inputStyle}
            >
              {branches.map(b => <option key={b.id} value={b.id}>{b.name} ({b.location || 'HQ'})</option>)}
            </select>
          </div>

          <h3 style={{ fontSize: '1.1rem', color: '#1e293b', marginBottom: '0.5rem' }}>📅 Weekend Days for Selected Branch</h3>
          <p style={{ color: '#64748b', fontSize: '0.9rem', marginBottom: '1rem' }}>Click days below to toggle them on or off for this specific branch.</p>
          
          {settingsMessage && <div style={{ padding: '12px 16px', background: settingsMessage.includes('✅') ? '#dcfce7' : '#fee2e2', color: settingsMessage.includes('✅') ? '#166534' : '#991b1b', borderRadius: '8px', marginBottom: '1.5rem', fontWeight: '600' }}>{settingsMessage}</div>}
          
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

const inputStyle = { width: '100%', padding: '12px 14px', borderRadius: '8px', border: '1px solid #cbd5e1', boxSizing: 'border-box', fontSize: '0.95rem', outline: 'none', background: '#ffffff', color: '#1e293b' };