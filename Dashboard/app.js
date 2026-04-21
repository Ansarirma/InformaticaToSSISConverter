async function loadDebugData() {
    try {
        const response = await fetch('../debug_result.json');
        if (!response.ok) throw new Error('Debug data not found. Please run the converter first.');
        
        const data = await response.json();
        
        document.getElementById('informatica-xml').textContent = data.InformaticaXml;
        document.getElementById('ssis-xml').textContent = data.SSISXml;
        document.getElementById('debug-log').textContent = data.Log;
        document.getElementById('timestamp').textContent = `Last Updated: ${data.Timestamp}`;
        
        const badge = document.getElementById('status-badge');
        badge.textContent = 'Data Loaded';
        badge.style.background = 'rgba(34, 197, 94, 0.2)';
        badge.style.color = '#4ade80';

    } catch (error) {
        console.error(error);
        document.getElementById('debug-log').textContent = 'Error: ' + error.message;
        const badge = document.getElementById('status-badge');
        badge.textContent = 'Error';
        badge.style.background = 'rgba(239, 68, 68, 0.2)';
        badge.style.color = '#f87171';
    }
}

function copyCode(elementId) {
    const text = document.getElementById(elementId).textContent;
    navigator.clipboard.writeText(text).then(() => {
        alert('Code copied to clipboard!');
    });
}

// Initial load
loadDebugData();

// Auto-refresh every 5 seconds if someone is debugging
setInterval(loadDebugData, 5000);
