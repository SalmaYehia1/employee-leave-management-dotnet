"use strict";

const vacationConnection = new signalR.HubConnectionBuilder()
    .withUrl("/vacationHub")
    .withAutomaticReconnect()
    .build();

// SMARTER ID CHECK: Looks in HTML attributes, hidden inputs, and the URL!
function currentEmployeeId() {
    // 1. Try finding the data-employee-id container
    const container = document.querySelector("[data-employee-id]");
    if (container) return container.dataset.employeeId;

    // 2. Try finding the hidden ID input (used in Edit views)
    const idInput = document.querySelector('input[name="id"]');
    if (idInput && idInput.value) return idInput.value;

    // 3. Try parsing it directly from the URL (e.g., /Employee/Details/5 or /Employee/Edit/5)
    const match = window.location.pathname.match(/\/Employee\/(Details|Edit)\/(\d+)/i);
    if (match) return match[2];

    return null;
}

vacationConnection.on("EmployeeCreated", function (data) {
    const ul = document.getElementById("employee-list-items");
    if (ul) {
        const noEmp = ul.querySelector("li em");
        if (noEmp && noEmp.textContent === "No employees found.") {
            ul.innerHTML = "";
        }
        const li = document.createElement("li");
        li.dataset.empId = data.id;
        li.innerHTML = `
            <a href="/Employee/Details/${data.id}" class="emp-name">${escapeHtml(data.fullName)}</a> - 
            <span class="emp-email">${escapeHtml(data.email || '')}</span>
            &nbsp;|&nbsp;
            <a href="/Employee/Edit/${data.id}">Edit</a>
        `;
        ul.appendChild(li);
    }
});

vacationConnection.on("EmployeeUpdated", function (data) {
    // 1. Update the list item (Index page)
    const listItem = document.querySelector(`li[data-emp-id="${data.employeeId}"]`);
    if (listItem) {
        const nameLink = listItem.querySelector('.emp-name');
        const emailSpan = listItem.querySelector('.emp-email');
        
        const parts = [data.firstName, data.middleName, data.lastName].filter(p => p && p.trim() !== "");
        const fullName = parts.join(" ");

        if (nameLink) nameLink.textContent = fullName;
        if (emailSpan) emailSpan.textContent = data.email || '';
    }

    // 2. Reload the page if we are looking at this exact employee's Details or Edit page
    const viewingEmpId = currentEmployeeId();
    if (viewingEmpId && parseInt(viewingEmpId) === data.employeeId) {
        window.location.reload();
    }
});

vacationConnection.on("VacationTypeAdded", function (vacationType) {
    const selects = document.querySelectorAll('select[name="vacationTypeId"], #vacationTypeId');
    selects.forEach(function (select) {
        if (!select.querySelector(`option[value="${vacationType.id}"]`)) {
            const option = document.createElement("option");
            option.value = vacationType.id;
            option.textContent = vacationType.name;
            select.appendChild(option);
        }
    });

    document.querySelectorAll("table").forEach(function (table) {
        const headerText = table.querySelector("thead")?.innerText?.toLowerCase() || table.innerText.toLowerCase();
        if (!headerText.includes("name") || !headerText.includes("default balance")) return;

        const tbody = table.querySelector("tbody");
        if (tbody && !tbody.querySelector(`tr[data-vacation-type-id="${vacationType.id}"]`)) {
            const row = document.createElement("tr");
            row.dataset.vacationTypeId = vacationType.id;
            row.innerHTML = `
                <td>${escapeHtml(vacationType.name)}</td>
                <td>${vacationType.defaultAllowance}</td>
                <td><a href="/VacationRequest/EditVacationType/${vacationType.id}">Edit</a></td>
            `;
            tbody.appendChild(row);
        }
    });
});

vacationConnection.on("VacationTypeUpdated", function (data) {
    const row = document.querySelector(`tr[data-vacation-type-id="${data.id}"]`);
    if (row) {
        const cells = row.querySelectorAll("td");
        if (cells.length >= 2) {
            cells[0].innerHTML = escapeHtml(data.name);
            cells[1].textContent = data.defaultAllowance;
        }
    }
    
    const selects = document.querySelectorAll('select[name="vacationTypeId"], #vacationTypeId');
    selects.forEach(function (select) {
        const option = select.querySelector(`option[value="${data.id}"]`);
        if (option) {
            option.textContent = data.name;
        }
    });
});

vacationConnection.on("BalanceUpdated", function (data) {
    const empId = currentEmployeeId();
    if (!empId || parseInt(empId) !== data.employeeId) return;

    const row = document.querySelector(`#balances-table tr[data-vacation-type-id="${data.vacationTypeId}"]`);
    if (row) {
        const balanceCell = row.querySelector(".balance-cell");
        const usedCell = row.querySelector(".used-cell");
        if (balanceCell) balanceCell.textContent = data.newBalance;
        if (usedCell) usedCell.textContent = data.newUsed;
    }
});

vacationConnection.on("VacationRequestAdded", function (data) {
    const empId = currentEmployeeId();
    if (!empId || parseInt(empId) !== data.employeeId) return;

    const tbody = document.querySelector("#history-table tbody");
    if (tbody) {
        const row = document.createElement("tr");
        row.innerHTML = `
            <td>${escapeHtml(data.vacationTypeName)}</td>
            <td>${data.startDate}</td>
            <td>${data.endDate}</td>
            <td>${data.daysRequested}</td>
            <td>${data.requestedOn}</td>
        `;
        tbody.insertBefore(row, tbody.firstChild);
    }
});

vacationConnection.on("WeekendDaysUpdated", function (dayNames) {
    const checkboxes = document.querySelectorAll("input[type='checkbox'][name='dayNames']");
    if (checkboxes.length > 0) {
        checkboxes.forEach(cb => {
            cb.checked = dayNames.includes(cb.value);
        });
    }
});

function escapeHtml(value) {
    if (!value) return "";
    const div = document.createElement("div");
    div.textContent = value;
    return div.innerHTML;
}

vacationConnection.start().catch(function (err) {
    console.error("SignalR connection failed:", err);
});
