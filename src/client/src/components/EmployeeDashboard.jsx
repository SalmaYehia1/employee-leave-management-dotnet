import React, { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import API from '../services/api';

export default function EmployeeDashboard({ onLogout }) {
  const [employeeData, setEmployeeData] = useState(null);
  const [vacationTypes, setVacationTypes] = useState([]);
  const [weekendDays, setWeekendDays] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchProfile();

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(API.defaults.baseURL ? API.defaults.baseURL.replace('/api', '/vacationHub') : 'http://localhost:5000/vacationHub', {
        accessTokenFactory: () => localStorage.getItem('token')
      })
      .withAutomaticReconnect()
      .build();

    connection.start().catch(err => console.error('SignalR Connection Error: ', err));

    connection.on('EmployeeUpdated', () => {
      fetchProfile();
    });

    connection.on('WeekendDaysUpdated', () => {
      fetchProfile();
    });

    return () => connection.stop();
  }, []);

  const fetchProfile = async () => {
    try {
      const res = await API.get('/employee/me');
      setEmployeeData(res.data);
      
      const typesRes = await API.get('/vacationrequest/types');
      setVacationTypes(typesRes.data);

      const activeBranchId = res.data?.branchId || res.data?.BranchId;
      if (activeBranchId) {
        const weekendRes = await API.get(`/settings/weekend-days?branchId=${activeBranchId}`);
        const days = weekendRes.data.map(d => typeof d === 'string' ? d : (d.dayName || ''));
        setWeekendDays(days);
      }
    } catch (err) {
      console.error("Error fetching employee profile:", err);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return <div style={{ padding: '3rem', textAlign: 'center', fontFamily: "'Inter', sans-serif" }}>Loading your portal...</div>;
  }

  const balances = employeeData?.vacationBalances || employeeData?.VacationBalances || [];
  const requests = employeeData?.vacationRequests || employeeData?.VacationRequests || [];
  const branchName = employeeData?.branch?.name || employeeData?.BranchName || 'Assigned Branch';
  const branchLocation = employeeData?.branch?.location || employeeData?.BranchLocation || 'HQ';
  const companyName = employeeData?.company?.name || employeeData?.CompanyName || 'Company Portal';
  const profileSummary = employeeData?.profileSummary || employeeData?.ProfileSummary || 'No professional summary provided.';

  return (
    <div style={{ padding: '2.5rem', maxWidth: '1200px', margin: 'auto', fontFamily: "'Inter', system-ui, sans-serif", background: '#f4f6f9', minHeight: '100vh', color: '#333' }}>
      
      {/* Top Header */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '2rem', background: '#ffffff', padding: '1.5rem 2.5rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
        <div>
          <h1 style={{ margin: 0, fontSize: '1.75rem', fontWeight: '800', color: '#1e293b' }}>
            Welcome, {employeeData?.firstName || employeeData?.FirstName} {employeeData?.lastName || employeeData?.LastName} 👋
          </h1>
          <p style={{ margin: '4px 0 0 0', color: '#64748b', fontWeight: '500' }}>🏢 {companyName} &bull; 📍 {branchName}</p>
        </div>
        <button onClick={onLogout} style={{ padding: '0.65rem 1.4rem', background: '#ef4444', color: '#fff', border: 'none', borderRadius: '8px', cursor: 'pointer', fontWeight: '600' }}>Logout</button>
      </div>

      {/* Professional Summary (NEW) */}
      <div style={{ background: '#ffffff', padding: '2rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)', marginBottom: '2rem' }}>
        <h2 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.25rem', marginBottom: '0.75rem' }}>🎯 Professional Summary</h2>
        <p style={{ color: '#475569', fontSize: '1.05rem', lineHeight: '1.6', margin: 0, background: '#f8fafc', padding: '1.25rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
          {profileSummary}
        </p>
      </div>

      {/* Company & Branch Info Overview Card */}
      <div style={{ background: '#ffffff', padding: '2rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)', marginBottom: '2rem' }}>
        <h2 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.25rem', marginBottom: '1rem' }}>🏢 Company & Branch Information</h2>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(250px, 1fr))', gap: '1.5rem' }}>
          <div style={{ background: '#f8fafc', padding: '1.25rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
            <span style={{ fontSize: '0.85rem', color: '#64748b', fontWeight: '600', display: 'block', marginBottom: '4px' }}>COMPANY NAME</span>
            <strong style={{ fontSize: '1.05rem', color: '#1e293b' }}>{companyName}</strong>
          </div>
          <div style={{ background: '#f8fafc', padding: '1.25rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
            <span style={{ fontSize: '0.85rem', color: '#64748b', fontWeight: '600', display: 'block', marginBottom: '4px' }}>ASSIGNED BRANCH</span>
            <strong style={{ fontSize: '1.05rem', color: '#2563eb' }}>{branchName} ({branchLocation})</strong>
          </div>
          <div style={{ background: '#f8fafc', padding: '1.25rem', borderRadius: '12px', border: '1px solid #e2e8f0' }}>
            <span style={{ fontSize: '0.85rem', color: '#64748b', fontWeight: '600', display: 'block', marginBottom: '8px' }}>BRANCH WEEKEND DAYS</span>
            <div style={{ display: 'flex', gap: '8px', flexWrap: 'wrap' }}>
              {weekendDays.length === 0 ? (
                <span style={{ color: '#94a3b8', fontSize: '0.9rem' }}>No weekends specified</span>
              ) : (
                weekendDays.map((day, idx) => (
                  <span key={idx} style={{ padding: '4px 10px', background: '#e0e7ff', color: '#3730a3', borderRadius: '6px', fontSize: '0.85rem', fontWeight: '700' }}>
                    {day}
                  </span>
                ))
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Vacation Balances Cards */}
      <div style={{ background: '#ffffff', padding: '2rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)', marginBottom: '2rem' }}>
        <h2 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.25rem', marginBottom: '1.25rem' }}>📉 My Vacation Balances (All Years)</h2>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))', gap: '1.25rem' }}>
          {balances.map((bal, idx) => {
            const total = bal.balance ?? bal.Balance ?? 0;
            const used = bal.used ?? bal.Used ?? 0;
            const year = bal.year ?? bal.Year ?? 'Current';
            const typeName = bal.vacationType?.name || bal.VacationTypeName || vacationTypes.find(vt => vt.id === bal.vacationTypeId)?.name || `Type #${bal.vacationTypeId}`;
            
            return (
              <div key={idx} style={{ background: '#f8fafc', padding: '1.25rem', borderRadius: '12px', border: '1px solid #e2e8f0', position: 'relative' }}>
                <span style={{ position: 'absolute', top: '12px', right: '12px', background: '#e0e7ff', color: '#3730a3', fontSize: '0.75rem', fontWeight: '700', padding: '2px 8px', borderRadius: '6px' }}>
                  {year}
                </span>
                <h3 style={{ margin: '0 0 10px 0', color: '#2563eb', fontSize: '1.1rem' }}>{typeName}</h3>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.9rem', color: '#64748b', marginBottom: '6px' }}>
                  <span>Total Allowance:</span>
                  <strong style={{ color: '#1e293b' }}>{total}</strong>
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.9rem', color: '#64748b', marginBottom: '6px' }}>
                  <span>Used Days:</span>
                  <strong style={{ color: '#dc2626' }}>{used}</strong>
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.95rem', fontWeight: '700', color: '#16a34a', marginTop: '10px', paddingTop: '8px', borderTop: '1px dashed #cbd5e1' }}>
                  <span>Remaining:</span>
                  <span>{total - used}</span>
                </div>
              </div>
            );
          })}
        </div>
      </div>

      {/* Vacation History Table */}
      <div style={{ background: '#ffffff', padding: '2rem', borderRadius: '16px', boxShadow: '0 4px 20px rgba(0,0,0,0.03)' }}>
        <h2 style={{ marginTop: 0, color: '#1e293b', fontSize: '1.25rem', marginBottom: '1.25rem' }}>⏳ My Vacation History</h2>
        <div style={{ overflowX: 'auto' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', background: '#fff', borderRadius: '8px', overflow: 'hidden' }}>
            <thead>
              <tr style={{ background: '#f8fafc', textAlign: 'left', fontSize: '0.85rem', color: '#475569', borderBottom: '2px solid #e2e8f0' }}>
                <th style={{ padding: '12px' }}>Type</th>
                <th style={{ padding: '12px' }}>From</th>
                <th style={{ padding: '12px' }}>To</th>
                <th style={{ padding: '12px' }}>Working Days (Excl.)</th>
                <th style={{ padding: '12px' }}>Total Days</th>
                <th style={{ padding: '12px' }}>Status</th>
              </tr>
            </thead>
            <tbody>
              {requests.length === 0 ? (
                <tr>
                  <td colSpan="6" style={{ padding: '24px', textAlign: 'center', color: '#94a3b8', fontSize: '0.9rem' }}>No vacation requests found.</td>
                </tr>
              ) : (
                requests.map((req, idx) => {
                  const reqTypeName = req.vacationType?.name || req.VacationTypeName || vacationTypes.find(vt => vt.id === req.vacationTypeId)?.name || 'Standard';
                  const startDate = req.startDate ? new Date(req.startDate) : null;
                  const endDate = req.endDate ? new Date(req.endDate) : null;
                  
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
                      <td style={{ padding: '12px', fontWeight: '600', color: '#2563eb' }}>{reqTypeName}</td>
                      <td style={{ padding: '12px', color: '#334155' }}>{startDate ? startDate.toLocaleDateString() : ''}</td>
                      <td style={{ padding: '12px', color: '#334155' }}>{endDate ? endDate.toLocaleDateString() : ''}</td>
                      <td style={{ padding: '12px', fontWeight: '700', color: '#16a34a' }}>{workingDays} days</td>
                      <td style={{ padding: '12px', color: '#64748b' }}>{totalCalendarDays} days</td>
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
  );
}