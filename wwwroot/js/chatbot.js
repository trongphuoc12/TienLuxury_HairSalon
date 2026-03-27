async function sendMessageToBot(userMessage) {
    try {
        const response = await fetch('/Chat/SendMessage', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json' 
            },
            body: JSON.stringify({ Message: userMessage }) 
        });

        if (!response.ok) {
            throw new Error('Lỗi kết nối mạng');
        }

        const data = await response.json();
        displayMessage(data.reply, 'bot'); 
    } catch (error) {
        console.error('Error:', error);
        displayMessage("Lỗi kết nối server!", 'error');
    }
}